using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation;

// Drives a single instrument for one session: a pool of bots submitting orders into a shared
// order book. Construct it once, then call Step(context, shock) once per session tick to advance
// it by the amount of simulated time the context carries — leaning into the context's directional
// pressure — and get a snapshot to broadcast. Deterministic: every random draw comes from streams
// derived off the scenario seed (orchestration, liquidity seeding, and one stream per bot), and
// every timestamp comes from the simulation clock. Not thread-safe by design — pumped from a
// single session loop (see SessionMarket).
public sealed class MarketSimulation
{
    #region - - - Fields - - -

    public const int DefaultBotCount = 25;

    private const int BookDepth = 8;

    private readonly OrderBook OrderBook = new();
    private readonly List<TradingBot> TradingBots;

    // Draws that belong to the instrument itself (how many bots act, which bots act) rather than
    // to any one bot — its own stream so bot streams stay untouched by orchestration changes.
    private readonly IRandomSource OrchestrationStream;

    private long m_NextOrderId;

    #endregion

    #region - - - Constructors - - -

    public MarketSimulation(SimulationSeed scenarioSeed, string symbol, string sector, int botCount, decimal openingPrice, DateTime simulationStartTime)
    {
        this.Symbol = symbol;
        this.Sector = sector;
        this.LastTradedPrice = openingPrice;
        this.OrchestrationStream = scenarioSeed.CreateStream("instrument-orchestration", symbol);

        this.TradingBots = new List<TradingBot>(botCount);
        for (var _BotIndex = 0; _BotIndex < botCount; _BotIndex++)
        {
            var _BotStream = scenarioSeed.CreateStream("bot", symbol, _BotIndex);
            this.TradingBots.Add(new TradingBot($"{symbol}-{_BotIndex:D3}", new RandomStrategy(_BotStream)));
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

    // Advance one tick: a random handful of bots act (each sizing to the context's time span and
    // leaning into its directional pressure), their orders match against the book, and the
    // resulting orders/trades plus the current depth and any active shock are returned.
    public MarketTick Step(TickContext tickContext, ActiveShockView? activeShock)
    {
        var _NewOrders = new List<OrderView>();
        var _ExecutedTrades = new List<TradeView>();

        var _ActingBotCount = this.OrchestrationStream.NextInt(3, 12);
        for (var _ActingBotIndex = 0; _ActingBotIndex < _ActingBotCount; _ActingBotIndex++)
        {
            var _ActingBot = this.TradingBots[this.OrchestrationStream.NextInt(0, this.TradingBots.Count)];
            var _OrderIntent = _ActingBot.Act(this.CurrentMarketView(), tickContext);
            if (_OrderIntent is null)
                continue;

            var _SubmittedOrder = new Order(++this.m_NextOrderId, _ActingBot.Id, _OrderIntent.Side, _OrderIntent.Price, _OrderIntent.Quantity, tickContext.SimulationTime);
            _NewOrders.Add(new OrderView(_SubmittedOrder.Id, _SubmittedOrder.BotId, _SubmittedOrder.Side.ToString(), _SubmittedOrder.Price, _SubmittedOrder.Quantity));

            foreach (var _ResultingTrade in this.OrderBook.Submit(_SubmittedOrder, tickContext.SimulationTime))
            {
                this.LastTradedPrice = _ResultingTrade.Price;
                _ExecutedTrades.Add(new TradeView(_ResultingTrade.Price, _ResultingTrade.Quantity, _ResultingTrade.AggressorSide.ToString(), _ResultingTrade.ExecutedAt));
            }
        }

        return this.BuildSnapshot(_NewOrders, _ExecutedTrades, activeShock);
    }

    // A snapshot with no fresh activity and no shock — the opening frame, so a client that joins
    // sees the seeded book immediately rather than waiting for the first trade.
    public MarketTick Snapshot() => this.BuildSnapshot(Array.Empty<OrderView>(), Array.Empty<TradeView>(), activeShock: null);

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

    private MarketView CurrentMarketView() => new(this.LastTradedPrice, this.OrderBook.BestBid, this.OrderBook.BestAsk);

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
