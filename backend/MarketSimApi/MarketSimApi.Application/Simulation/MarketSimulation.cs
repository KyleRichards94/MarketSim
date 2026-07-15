using MarketSimApi.Application.Simulation.Determinism;
using MarketSimApi.Application.Simulation.Strategies;

namespace MarketSimApi.Application.Simulation;

// Drives a single instrument for one session: a POPULATION of bot archetypes (amplifiers,
// brakes, liquidity, leverage & risk, event-driven — see the Trading Bot Architecture canvas)
// submitting orders into a shared order book. Each tick the simulation:
//   1. refreshes what the bots can see (rolling price history, buy/sell imbalance, book depth,
//      the live shock signal, and the fair-value anchor),
//   2. drifts the anchor (slow random walk + lasting re-pricing while a shock is active) and
//      folds an anchor-pull into the tick's directional pressure (the runaway-price guardrail),
//   3. lets a random handful of bots act, clamping every order into the tick's limit-up/down
//      band (the circuit-breaker guardrail) before it reaches the book.
// Deterministic: every random draw comes from streams derived off the scenario seed and every
// timestamp from the simulation clock. Not thread-safe by design — pumped from a single
// session loop (see SessionMarket).
public sealed class MarketSimulation
{
    #region - - - Fields - - -

    private const int BookDepth = 8;

    // One knob for stress testing: multiplies every archetype's head-count AND the number of
    // bots that act each tick, so overall trade volume scales with it. 10 => 250 bots per
    // instrument (3,000 per 12-instrument session).
    private const int PopulationScale = 10;

    // How many of the population act on one tick, expressed at base scale (before
    // PopulationScale): between 3 and 12 of every 25 bots.
    private const int BaseActingBotsMin = 3;
    private const int BaseActingBotsMax = 12;

    // --- Population mix (the game-design lever): tag, base head-count, and factory per
    // archetype. Actual head-count = base x PopulationScale. ---
    private static readonly (string Tag, int BaseCount, Func<IRandomSource, ITradingStrategy> CreateStrategy)[] s_DefaultBotMix =
    [
        ("mm", 5, stream => new MarketMakerStrategy(stream)),
        ("mom", 4, stream => new MomentumStrategy(stream)),
        ("rev", 3, stream => new MeanReversionStrategy(stream)),
        ("val", 3, stream => new ValueAnchorStrategy(stream)),
        ("herd", 2, stream => new HerdStrategy(stream)),
        ("lev", 2, stream => new LeveragedLongStrategy(stream)),
        ("short", 2, stream => new ShortSellerStrategy(stream)),
        ("news", 2, stream => new NewsOverreactorStrategy(stream)),
        ("whale", 1, stream => new WhaleStrategy(stream)),
        ("noise", 1, stream => new RandomStrategy(stream)),
    ];

    // --- Guardrails ---

    // Circuit breaker: no order may be priced further than this from the tick's opening price,
    // so a single tick can never gap the market by more than the band (limit up-down).
    private const decimal MaxTickMovePercent = 0.10m;

    // Anchor-pull: how strongly the gap to fair value leans on the tick's directional pressure,
    // and the most pressure the anchor alone may exert.
    private const double AnchorPullGain = 3.0;
    private const double MaxAnchorPullPressure = 0.5;

    // Fair value wanders ~1.5% per simulated trading day (scaled by sqrt-time, Brownian).
    private const double AnchorDailyDriftPercent = 0.015; // Questionable... 
    private const double TradingDaySeconds = 23400.0;

    // --- Bot sight windows ---
    private const int PriceHistoryTicks = 32;
    private const int ImbalanceWindowTicks = 8;

    private readonly OrderBook OrderBook = new();
    private readonly List<TradingBot> TradingBots;
    private readonly IRandomSource OrchestrationStream;
    private readonly IRandomSource AnchorDriftStream;

    // Rolling last-traded prices (oldest first) and per-tick aggressor volumes for imbalance.
    private readonly List<decimal> m_RecentPriceHistory = new(PriceHistoryTicks);
    private readonly Queue<int> m_RecentBuyVolumes = new(ImbalanceWindowTicks);
    private readonly Queue<int> m_RecentSellVolumes = new(ImbalanceWindowTicks);

    private decimal m_AnchorPrice;
    private long m_NextOrderId;

    #endregion

    #region - - - Constructors - - -

    public MarketSimulation(SimulationSeed scenarioSeed, string symbol, string sector, decimal openingPrice, DateTime simulationStartTime)
    {
        this.Symbol = symbol;
        this.Sector = sector;
        this.LastTradedPrice = openingPrice;
        this.m_AnchorPrice = openingPrice;
        this.OrchestrationStream = scenarioSeed.CreateStream("instrument-orchestration", symbol);
        this.AnchorDriftStream = scenarioSeed.CreateStream("anchor-drift", symbol);

        // Build the population from the mix table, scaled by PopulationScale. The stream index
        // runs across the whole population in mix order, so bot streams stay stable per
        // (symbol, index).
        this.TradingBots = new List<TradingBot>();
        var _BotStreamIndex = 0;
        foreach (var (_ArchetypeTag, _BaseCount, _CreateStrategy) in s_DefaultBotMix)
        {
            var _HeadCount = _BaseCount * PopulationScale;
            for (var _MemberIndex = 0; _MemberIndex < _HeadCount; _MemberIndex++)
            {
                var _BotStream = scenarioSeed.CreateStream("bot", symbol, _BotStreamIndex++);
                this.TradingBots.Add(new TradingBot($"{symbol}-{_ArchetypeTag}-{_MemberIndex:D3}", _CreateStrategy(_BotStream)));
            }
        }

        this.SeedLiquidity(scenarioSeed.CreateStream("seed-liquidity", symbol), openingPrice, simulationStartTime);
    }

    #endregion

    #region - - - Properties - - -

    public string Symbol { get; }

    public string Sector { get; }

    public decimal LastTradedPrice { get; private set; }

    #endregion

    #region - - - Methods - - -

    public MarketTick Step(TickContext tickContext, ActiveShockView? activeShock)
    {
        // 1. Guardrail: move the fair-value anchor, then lean the tick's pressure toward it.
        this.DriftAnchor(tickContext, activeShock);
        var _GuardedContext = tickContext with { DriftPressure = this.ApplyAnchorPull(tickContext.DriftPressure) };

        // 2. What every bot sees this tick (history/imbalance/depth are tick-start snapshots;
        //    last price and top of book stay live as trades execute within the tick).
        var _ShockSignal = ToShockSignal(activeShock);
        var _BuySellImbalance = this.MeasureBuySellImbalance();
        var _VisibleBidDepth = SumDepth(this.OrderBook.TopBids(BookDepth));
        var _VisibleAskDepth = SumDepth(this.OrderBook.TopAsks(BookDepth));

        // 3. Circuit breaker band for the tick.
        var _TickOpenPrice = this.LastTradedPrice;
        var _BandFloor = OrderPricing.Round(_TickOpenPrice * (1m - MaxTickMovePercent));
        var _BandCeiling = OrderPricing.Round(_TickOpenPrice * (1m + MaxTickMovePercent));

        var _NewOrders = new List<OrderView>();
        var _ExecutedTrades = new List<TradeView>();
        var _TickBuyVolume = 0;
        var _TickSellVolume = 0;

        var _ActingBotCount = this.OrchestrationStream.NextInt(BaseActingBotsMin * PopulationScale, BaseActingBotsMax * PopulationScale);
        for (var _ActingBotIndex = 0; _ActingBotIndex < _ActingBotCount; _ActingBotIndex++)
        {
            var _ActingBot = this.TradingBots[this.OrchestrationStream.NextInt(0, this.TradingBots.Count)];
            var _MarketView = new MarketView(
                this.LastTradedPrice,
                this.OrderBook.BestBid,
                this.OrderBook.BestAsk,
                this.m_AnchorPrice,
                this.m_RecentPriceHistory,
                _BuySellImbalance,
                _VisibleBidDepth,
                _VisibleAskDepth,
                _ShockSignal);

            var _OrderIntent = _ActingBot.Act(_MarketView, _GuardedContext);
            if (_OrderIntent is null)
                continue;

            // Circuit breaker: clamp the order into the tick's limit-up/down band.
            var _ClampedPrice = Math.Clamp(_OrderIntent.Price, _BandFloor, _BandCeiling);

            var _SubmittedOrder = new Order(++this.m_NextOrderId, _ActingBot.Id, _OrderIntent.Side, _ClampedPrice, _OrderIntent.Quantity, tickContext.SimulationTime);
            _NewOrders.Add(new OrderView(_SubmittedOrder.Id, _SubmittedOrder.BotId, _SubmittedOrder.Side.ToString(), _SubmittedOrder.Price, _SubmittedOrder.Quantity));

            foreach (var _ResultingTrade in this.OrderBook.Submit(_SubmittedOrder, tickContext.SimulationTime))
            {
                this.LastTradedPrice = _ResultingTrade.Price;
                _ExecutedTrades.Add(new TradeView(_ResultingTrade.Price, _ResultingTrade.Quantity, _ResultingTrade.AggressorSide.ToString(), _ResultingTrade.ExecutedAt));

                if (_ResultingTrade.AggressorSide == OrderSide.Buy)
                    _TickBuyVolume += _ResultingTrade.Quantity;
                else
                    _TickSellVolume += _ResultingTrade.Quantity;
            }
        }

        this.RecordTickHistory(_TickBuyVolume, _TickSellVolume);

        return this.BuildSnapshot(_NewOrders, _ExecutedTrades, activeShock);
    }

    // A snapshot with no fresh activity and no shock — the opening frame, so a client that joins
    // sees the seeded book immediately rather than waiting for the first trade.
    public MarketTick Snapshot() => this.BuildSnapshot(Array.Empty<OrderView>(), Array.Empty<TradeView>(), activeShock: null);

    // Fair value wanders slowly (Brownian in sqrt of simulated time) — and while a news shock is
    // in force it re-prices toward the shock's direction, spreading the shock's full magnitude
    // across its duration. News therefore moves the LEVEL the market settles at, while the
    // anchor-pull stops any run from compounding away from that level forever.
    private void DriftAnchor(TickContext tickContext, ActiveShockView? activeShock)
    {
        var _SpanDays = tickContext.SimulatedSpan.TotalSeconds / TradingDaySeconds;
        var _RandomDrift = (this.AnchorDriftStream.NextDouble() * 2 - 1) * AnchorDailyDriftPercent * Math.Sqrt(_SpanDays);
        var _ShockRepricing = 0.0;

        if (activeShock is not null && activeShock.DurationSeconds > 0)
        {
            var _LifeFractionThisTick = Math.Min(tickContext.SimulatedSpan.TotalSeconds / activeShock.DurationSeconds, 1.0);
            var _DirectionSign = activeShock.Direction == "Bullish" ? 1.0 : -1.0;
            _ShockRepricing = _DirectionSign * (double)activeShock.Magnitude * _LifeFractionThisTick;
        }

        this.m_AnchorPrice = Math.Max(0.01m, Math.Round(this.m_AnchorPrice * (1m + (decimal)(_RandomDrift + _ShockRepricing)), 4));
    }

    // The valuation-anchor guardrail: the further price strays from fair value, the harder the
    // tick's pressure leans back toward it.
    private double ApplyAnchorPull(double contextPressure)
    {
        if (this.m_AnchorPrice <= 0m)
            return contextPressure;

        var _GapToAnchor = (double)((this.m_AnchorPrice - this.LastTradedPrice) / this.m_AnchorPrice);
        var _PullPressure = Math.Clamp(_GapToAnchor * AnchorPullGain, -MaxAnchorPullPressure, MaxAnchorPullPressure);

        return Math.Clamp(contextPressure + _PullPressure, -1d, 1d);
    }

    // Recent aggressor volume skew in [-1, 1]: +1 = pure buying stampede, -1 = pure selling.
    private double MeasureBuySellImbalance()
    {
        var _TotalBuyVolume = this.m_RecentBuyVolumes.Sum();
        var _TotalSellVolume = this.m_RecentSellVolumes.Sum();
        var _TotalVolume = _TotalBuyVolume + _TotalSellVolume;

        return _TotalVolume == 0 ? 0.0 : (_TotalBuyVolume - _TotalSellVolume) / (double)_TotalVolume;
    }

    private void RecordTickHistory(int tickBuyVolume, int tickSellVolume)
    {
        this.m_RecentPriceHistory.Add(this.LastTradedPrice);
        if (this.m_RecentPriceHistory.Count > PriceHistoryTicks)
            this.m_RecentPriceHistory.RemoveAt(0);

        this.m_RecentBuyVolumes.Enqueue(tickBuyVolume);
        this.m_RecentSellVolumes.Enqueue(tickSellVolume);
        if (this.m_RecentBuyVolumes.Count > ImbalanceWindowTicks)
        {
            this.m_RecentBuyVolumes.Dequeue();
            this.m_RecentSellVolumes.Dequeue();
        }
    }

    private static ShockSignal? ToShockSignal(ActiveShockView? activeShock)
        => activeShock is null
            ? null
            : new ShockSignal(
                activeShock.Direction == "Bullish" ? 1 : -1,
                activeShock.Magnitude,
                activeShock.DurationSeconds > 0 ? activeShock.RemainingSeconds / (double)activeShock.DurationSeconds : 0.0);

    private static int SumDepth(IReadOnlyList<PriceLevelView> levels)
    {
        var _TotalQuantity = 0;
        foreach (var _Level in levels)
            _TotalQuantity += _Level.Quantity;

        return _TotalQuantity;
    }

    private MarketTick BuildSnapshot(IReadOnlyList<OrderView> newOrders, IReadOnlyList<TradeView> executedTrades, ActiveShockView? activeShock)
        => new(
            this.Symbol,
            this.Sector,
            this.LastTradedPrice,
            newOrders,
            executedTrades,
            this.OrderBook.TopBids(BookDepth),
            this.OrderBook.TopAsks(BookDepth),
            activeShock);

    // Prime the book with resting liquidity either side of the opening price so there is depth
    // to trade against from the very first tick, instead of an empty book.
    private void SeedLiquidity(IRandomSource liquidityStream, decimal openingPrice, DateTime simulationStartTime)
    {
        for (var _LevelOffset = 1; _LevelOffset <= BookDepth; _LevelOffset++)
        {
            this.OrderBook.Submit(
                new Order(++this.m_NextOrderId, "seed", OrderSide.Buy, openingPrice - _LevelOffset * 0.10m, liquidityStream.NextInt(10, 50), simulationStartTime),
                simulationStartTime);
            this.OrderBook.Submit(
                new Order(++this.m_NextOrderId, "seed", OrderSide.Sell, openingPrice + _LevelOffset * 0.10m, liquidityStream.NextInt(10, 50), simulationStartTime),
                simulationStartTime);
        }
    }

    #endregion
}
