using System.Collections.Concurrent;
using MarketSimApi.Application.Simulation.Determinism;
using MarketSimApi.Application.Simulation.Strategies;
using MarketSimApi.Application.Simulation.Trading;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Simulation;

// Drives a single instrument for one session: a POPULATION of bot archetypes (amplifiers,
// brakes, liquidity, leverage & risk, event-driven — see the Trading Bot Architecture canvas)
// AND the session's players, all submitting orders into ONE shared order book. Each tick the
// simulation:
//   1. refreshes what the bots can see (rolling price history, buy/sell imbalance, book depth,
//      the live shock signal, and the fair-value anchor),
//   2. drifts the anchor (slow random walk + lasting re-pricing while a shock is active) and
//      folds an anchor-pull into the tick's directional pressure (the runaway-price guardrail),
//   3. PLAYER FLOW FIRST: drains queued player orders/cancels and fires due stop-loss /
//      take-profit triggers into the book — players consume liquidity, rest as depth, and
//      move price exactly like bots do,
//   4. lets a random handful of bots act against whatever the players just did, clamping every
//      order into the tick's limit-up/down band (the circuit-breaker guardrail, players
//      included) before it reaches the book.
// Seeded runs are bit-identical ONLY while no player trades — the moment a player acts they
// perturb the shared book and the run legitimately becomes their own. Not thread-safe by
// design — pumped from a single session loop (see SessionMarket); hub threads only ever touch
// the pending-command queue.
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

    // The tape tag player orders carry instead of a bot id — anonymous on the shared feed.
    private const string PlayerParticipantTag = "player";

    // Rejection/cancel reasons surfaced on the order log and the "OrderUpdate" stream.
    private const string ReasonInsufficientCash = "Insufficient cash for this order.";
    private const string ReasonInsufficientPosition = "You do not hold enough shares to sell that quantity.";
    private const string ReasonNoPositionToProtect = "No open position to protect — buy shares first.";
    private const string ReasonPositionClosed = "The position was closed before the trigger fired.";
    private const string ReasonPositionShrank = "The position was smaller than the order when the trigger fired.";
    private const string ReasonCancelledByUser = "Cancelled by user.";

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

    // --- Player flow. Hub threads ENQUEUE commands; everything else here is touched only by
    // the sim loop inside Step(). ---
    private readonly ConcurrentQueue<object> PendingPlayerCommands = new();

    // The player orders currently resting in the shared book (keyed by book order id, so a
    // bot trading into one is settled on the spot), every live ticket by id (for cancels),
    // and the armed stop-loss/take-profit triggers awaiting their price.
    private readonly Dictionary<long, PlayerOrderTicket> RestingPlayerOrdersByBookId = new();
    private readonly Dictionary<Guid, PlayerOrderTicket> LivePlayerOrdersByTicketId = new();
    private readonly List<PlayerOrderTicket> ArmedTriggers = new();

    // Order-lifecycle events produced during Step, drained by SessionMarket after each tick.
    private readonly List<PlayerOrderEvent> m_PendingPlayerEvents = new();

    private decimal m_AnchorPrice;
    private long m_NextOrderId;
    private long m_LastTickIndex;
    private DateTime m_LastSimTime;

    #endregion

    #region - - - Constructors - - -

    public MarketSimulation(SimulationSeed scenarioSeed, string symbol, string sector, decimal openingPrice, DateTime simulationStartTime)
    {
        this.Symbol = symbol;
        this.Sector = sector;
        this.LastTradedPrice = openingPrice;
        this.m_AnchorPrice = openingPrice;
        this.m_LastSimTime = simulationStartTime;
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

    // Queue a player order for the next tick. Hub-thread safe; the order is activated inside
    // Step(), stamped with the tick it actually hit the book on.
    public void QueuePlayerOrder(PlayerOrderTicket ticket)
        => this.PendingPlayerCommands.Enqueue(ticket);

    // Queue a player cancel. Only the owner's cancel lands; unknown/terminal ids no-op.
    public void QueuePlayerCancel(Guid orderId, Guid userId)
        => this.PendingPlayerCommands.Enqueue(new PlayerCancelCommand(orderId, userId));

    // Hand the tick's player-order lifecycle events to the session loop (sim thread only).
    public IReadOnlyList<PlayerOrderEvent> DrainPlayerEvents()
    {
        if (this.m_PendingPlayerEvents.Count == 0)
            return [];

        var _Drained = new List<PlayerOrderEvent>(this.m_PendingPlayerEvents);
        this.m_PendingPlayerEvents.Clear();
        return _Drained;
    }

    // Teardown sweep: cancel every resting order (releasing its escrow) and disarm every
    // trigger, so no order-log row is left claiming to be Working after its session stopped.
    // Must run when the sim loop is no longer stepping.
    public void CancelAllPlayerOrders(string reason)
    {
        foreach (var _Ticket in this.LivePlayerOrdersByTicketId.Values.ToList())
            this.RetirePlayerOrder(_Ticket, reason, this.m_LastTickIndex, this.m_LastSimTime);
    }

    public MarketTick Step(TickContext tickContext, ActiveShockView? activeShock)
    {
        this.m_LastTickIndex = tickContext.TickIndex;
        this.m_LastSimTime = tickContext.SimulationTime;

        // 1. Guardrail: move the fair-value anchor, then lean the tick's pressure toward it.
        this.DriftAnchor(tickContext, activeShock);
        var _GuardedContext = tickContext with { DriftPressure = this.ApplyAnchorPull(tickContext.DriftPressure) };

        // 2. Circuit breaker band for the tick — everyone's orders, player and bot alike, are
        //    clamped into it.
        var _TickOpenPrice = this.LastTradedPrice;
        var _BandFloor = OrderPricing.Round(_TickOpenPrice * (1m - MaxTickMovePercent));
        var _BandCeiling = OrderPricing.Round(_TickOpenPrice * (1m + MaxTickMovePercent));

        var _NewOrders = new List<OrderView>();
        var _ExecutedTrades = new List<TradeView>();
        var _TickBuyVolume = 0;
        var _TickSellVolume = 0;

        // 3. PLAYER FLOW FIRST: queued placements/cancels, then the trigger watch — into the
        //    same book the bots are about to trade. The bots react to whatever players did.
        this.ProcessPlayerFlow(tickContext, _BandFloor, _BandCeiling, _NewOrders, _ExecutedTrades, ref _TickBuyVolume, ref _TickSellVolume);

        // 4. What every bot sees this tick (history/imbalance/depth are snapshots taken AFTER
        //    player flow, so resting player orders are visible depth like anyone else's;
        //    last price and top of book stay live as trades execute within the tick).
        var _ShockSignal = ToShockSignal(activeShock);
        var _BuySellImbalance = this.MeasureBuySellImbalance();
        var _VisibleBidDepth = SumDepth(this.OrderBook.TopBids(BookDepth));
        var _VisibleAskDepth = SumDepth(this.OrderBook.TopAsks(BookDepth));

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
            this.SubmitAndRecord(_SubmittedOrder, takerTicket: null, tickContext, _NewOrders, _ExecutedTrades, ref _TickBuyVolume, ref _TickSellVolume);
        }

        this.RecordTickHistory(_TickBuyVolume, _TickSellVolume);

        return this.BuildSnapshot(_NewOrders, _ExecutedTrades, activeShock);
    }

    // A snapshot with no fresh activity and no shock — the opening frame, so a client that joins
    // sees the seeded book immediately rather than waiting for the first trade.
    public MarketTick Snapshot() => this.BuildSnapshot(Array.Empty<OrderView>(), Array.Empty<TradeView>(), activeShock: null);

    // ------------------------------------------------------------------
    // Player flow — one entry point, called at the top of every Step.
    // ------------------------------------------------------------------

    private void ProcessPlayerFlow(TickContext tickContext, decimal bandFloor, decimal bandCeiling, List<OrderView> newOrders, List<TradeView> executedTrades, ref int tickBuyVolume, ref int tickSellVolume)
    {
        while (this.PendingPlayerCommands.TryDequeue(out var _Command))
        {
            if (_Command is PlayerOrderTicket _Ticket)
                this.ActivatePlayerOrder(_Ticket, tickContext, bandFloor, bandCeiling, newOrders, executedTrades, ref tickBuyVolume, ref tickSellVolume);
            else if (_Command is PlayerCancelCommand _Cancel)
                this.CancelPlayerOrder(_Cancel, tickContext);
        }

        // The trigger watch: armed stop-losses / take-profits check the last traded price
        // once per tick and fire as aggressive sells through the same submit path.
        if (this.ArmedTriggers.Count > 0)
        {
            foreach (var _ArmedTrigger in this.ArmedTriggers.ToList())
                this.EvaluateTrigger(_ArmedTrigger, tickContext, bandFloor, bandCeiling, newOrders, executedTrades, ref tickBuyVolume, ref tickSellVolume);
        }
    }

    // A placement's first contact with the market. Market/limit orders reserve their escrow
    // and go straight into the book; stop types arm their trigger and wait.
    private void ActivatePlayerOrder(PlayerOrderTicket ticket, TickContext tickContext, decimal bandFloor, decimal bandCeiling, List<OrderView> newOrders, List<TradeView> executedTrades, ref int tickBuyVolume, ref int tickSellVolume)
    {
        ticket.MarkPlaced(tickContext.TickIndex, tickContext.SimulationTime);

        if (ticket.Type is PlayerOrderType.StopLoss or PlayerOrderType.TakeProfit)
        {
            this.ArmTrigger(ticket, tickContext);
            return;
        }

        // Market orders price at the band edge (as aggressive as this tick allows); limit
        // orders keep the user's price, clamped into the band like every bot order.
        var _TakerSide = ticket.Side == PlayerOrderSide.Buy ? OrderSide.Buy : OrderSide.Sell;
        var _SubmitPrice = ticket.Type == PlayerOrderType.Market
            ? (_TakerSide == OrderSide.Buy ? bandCeiling : bandFloor)
            : OrderPricing.Round(Math.Clamp(ticket.LimitPrice!.Value, bandFloor, bandCeiling));

        // The escrow that guarantees every future fill can settle: worst-case cash for buys,
        // the shares themselves for sells.
        if (_TakerSide == OrderSide.Buy)
        {
            if (!ticket.Portfolio.TryReserveCash(_SubmitPrice * ticket.Quantity))
            {
                ticket.Complete(PlayerOrderStatus.Rejected, ReasonInsufficientCash, tickContext.TickIndex, tickContext.SimulationTime);
                this.EmitPlayerEvent(ticket, includeBalance: false);
                return;
            }
        }
        else if (!ticket.Portfolio.TryReserveShares(ticket.Symbol, ticket.Quantity))
        {
            ticket.Complete(PlayerOrderStatus.Rejected, ReasonInsufficientPosition, tickContext.TickIndex, tickContext.SimulationTime);
            this.EmitPlayerEvent(ticket, includeBalance: false);
            return;
        }

        ticket.ReservationPrice = _SubmitPrice;
        this.SubmitPlayerBookOrder(ticket, _TakerSide, _SubmitPrice, ticket.Quantity, tickContext, newOrders, executedTrades, ref tickBuyVolume, ref tickSellVolume);
    }

    private void ArmTrigger(PlayerOrderTicket ticket, TickContext tickContext)
    {
        var _HeldQuantity = ticket.Portfolio.HeldQuantity(ticket.Symbol);
        if (_HeldQuantity == 0 || _HeldQuantity < ticket.Quantity)
        {
            ticket.Complete(
                PlayerOrderStatus.Rejected,
                _HeldQuantity == 0 ? ReasonNoPositionToProtect : ReasonInsufficientPosition,
                tickContext.TickIndex, tickContext.SimulationTime);
            this.EmitPlayerEvent(ticket, includeBalance: false);
            return;
        }

        this.ArmedTriggers.Add(ticket);
        this.LivePlayerOrdersByTicketId[ticket.ID] = ticket;
        this.EmitPlayerEvent(ticket, includeBalance: false);
    }

    // Put a player order into the shared book through the exact same submit path bots use.
    // In-tick fills settle immediately; any remainder rests as real depth.
    private void SubmitPlayerBookOrder(PlayerOrderTicket ticket, OrderSide side, decimal price, int quantity, TickContext tickContext, List<OrderView> newOrders, List<TradeView> executedTrades, ref int tickBuyVolume, ref int tickSellVolume)
    {
        var _BookOrder = new Order(++this.m_NextOrderId, PlayerParticipantTag, side, price, quantity, tickContext.SimulationTime);
        ticket.BookOrder = _BookOrder;

        this.SubmitAndRecord(_BookOrder, ticket, tickContext, newOrders, executedTrades, ref tickBuyVolume, ref tickSellVolume);

        if (_BookOrder.Remaining > 0)
        {
            this.RestingPlayerOrdersByBookId[_BookOrder.Id] = ticket;
            this.LivePlayerOrdersByTicketId[ticket.ID] = ticket;
            this.EmitPlayerEvent(ticket, includeBalance: ticket.FilledQuantity > 0);
        }
        else
        {
            this.LivePlayerOrdersByTicketId.Remove(ticket.ID);
            this.CompleteFilledTicket(ticket, tickContext.TickIndex, tickContext.SimulationTime);
        }
    }

    // The one submit path everyone shares. Records the order and its trades on the tape,
    // keeps last price / aggressor volumes current, and settles any player on either side of
    // every print — the aggressor when takerTicket is a player, the resting side via the
    // book-id registry (a bot trading into a player's resting order settles it right here).
    private void SubmitAndRecord(Order order, PlayerOrderTicket? takerTicket, TickContext tickContext, List<OrderView> newOrders, List<TradeView> executedTrades, ref int tickBuyVolume, ref int tickSellVolume)
    {
        newOrders.Add(new OrderView(order.Id, order.BotId, order.Side.ToString(), order.Price, order.Quantity));

        foreach (var _ResultingTrade in this.OrderBook.Submit(order, tickContext.SimulationTime))
        {
            this.LastTradedPrice = _ResultingTrade.Price;
            executedTrades.Add(new TradeView(_ResultingTrade.Price, _ResultingTrade.Quantity, _ResultingTrade.AggressorSide.ToString(), _ResultingTrade.ExecutedAt));

            if (_ResultingTrade.AggressorSide == OrderSide.Buy)
                tickBuyVolume += _ResultingTrade.Quantity;
            else
                tickSellVolume += _ResultingTrade.Quantity;

            if (takerTicket is not null)
                this.SettleTakerFill(takerTicket, _ResultingTrade);

            this.SettleRestingPlayerFill(_ResultingTrade, tickContext);
        }
    }

    // The player was the aggressor: fills print at the RESTING side's price, at or better
    // than the escrowed price, so buys refund the difference automatically.
    private void SettleTakerFill(PlayerOrderTicket ticket, Trade trade)
    {
        if (ticket.Side == PlayerOrderSide.Buy)
            ticket.Portfolio.ApplyReservedBuyFill(ticket.Symbol, trade.Quantity, trade.Price, ticket.ReservationPrice);
        else
            ticket.Portfolio.ApplyReservedSellFill(ticket.Symbol, trade.Quantity, trade.Price);

        ticket.RecordFill(trade.Quantity, trade.Price * trade.Quantity);
    }

    // Someone traded into a player's RESTING order: settle the maker side of the print (the
    // resting order fills at its own price — exactly the escrowed one).
    private void SettleRestingPlayerFill(Trade trade, TickContext tickContext)
    {
        if (!this.RestingPlayerOrdersByBookId.TryGetValue(trade.RestingOrderId, out var _MakerTicket))
            return;

        if (_MakerTicket.Side == PlayerOrderSide.Buy)
            _MakerTicket.Portfolio.ApplyReservedBuyFill(_MakerTicket.Symbol, trade.Quantity, trade.Price, _MakerTicket.ReservationPrice);
        else
            _MakerTicket.Portfolio.ApplyReservedSellFill(_MakerTicket.Symbol, trade.Quantity, trade.Price);

        _MakerTicket.RecordFill(trade.Quantity, trade.Price * trade.Quantity);

        if (_MakerTicket.BookOrder is { Remaining: 0 })
        {
            this.RestingPlayerOrdersByBookId.Remove(trade.RestingOrderId);
            this.LivePlayerOrdersByTicketId.Remove(_MakerTicket.ID);
            this.CompleteFilledTicket(_MakerTicket, tickContext.TickIndex, tickContext.SimulationTime);
        }
        else
        {
            this.EmitPlayerEvent(_MakerTicket, includeBalance: true);
        }
    }

    // A ticket whose book order is done: Filled when every requested share executed;
    // PartiallyFilled when a trigger had to fire for fewer shares than the order asked
    // (the position shrank between arming and firing).
    private void CompleteFilledTicket(PlayerOrderTicket ticket, long tickIndex, DateTime simTime)
    {
        ticket.Complete(
            ticket.FilledQuantity >= ticket.Quantity ? PlayerOrderStatus.Filled : PlayerOrderStatus.PartiallyFilled,
            ticket.FilledQuantity >= ticket.Quantity ? null : ReasonPositionShrank,
            tickIndex, simTime);
        this.EmitPlayerEvent(ticket, includeBalance: true);
    }

    private void CancelPlayerOrder(PlayerCancelCommand command, TickContext tickContext)
    {
        if (!this.LivePlayerOrdersByTicketId.TryGetValue(command.OrderId, out var _Ticket) || _Ticket.UserID != command.UserId)
            return;

        this.RetirePlayerOrder(_Ticket, ReasonCancelledByUser, tickContext.TickIndex, tickContext.SimulationTime);
    }

    // Withdraw one live ticket: pull its remainder out of the book (releasing the escrow it
    // no longer needs) or disarm its trigger, then journal the terminal state.
    private void RetirePlayerOrder(PlayerOrderTicket ticket, string reason, long tickIndex, DateTime simTime)
    {
        if (ticket.BookOrder is { } _BookOrder)
        {
            this.OrderBook.TryCancel(_BookOrder.Id);
            this.RestingPlayerOrdersByBookId.Remove(_BookOrder.Id);

            if (ticket.Side == PlayerOrderSide.Buy)
                ticket.Portfolio.ReleaseReservedCash(ticket.ReservationPrice * _BookOrder.Remaining);
            else
                ticket.Portfolio.ReleaseReservedShares(ticket.Symbol, _BookOrder.Remaining);
        }
        else
        {
            this.ArmedTriggers.Remove(ticket);
        }

        this.LivePlayerOrdersByTicketId.Remove(ticket.ID);
        ticket.Complete(
            ticket.FilledQuantity > 0 ? PlayerOrderStatus.PartiallyFilled : PlayerOrderStatus.Cancelled,
            reason, tickIndex, simTime);
        this.EmitPlayerEvent(ticket, includeBalance: false);
    }

    // The armed watch: stop-loss fires at or below its trigger, take-profit at or above.
    // Firing converts the ticket into an aggressive sell for as many shares as the position
    // still has free, through the same submit path as everything else.
    private void EvaluateTrigger(PlayerOrderTicket ticket, TickContext tickContext, decimal bandFloor, decimal bandCeiling, List<OrderView> newOrders, List<TradeView> executedTrades, ref int tickBuyVolume, ref int tickSellVolume)
    {
        var _Fires = ticket.Type == PlayerOrderType.StopLoss
            ? this.LastTradedPrice <= ticket.TriggerPrice
            : this.LastTradedPrice >= ticket.TriggerPrice;

        if (!_Fires)
            return;

        this.ArmedTriggers.Remove(ticket);

        var _SellableQuantity = Math.Min(ticket.RemainingQuantity, ticket.Portfolio.FreeQuantity(ticket.Symbol));
        if (_SellableQuantity == 0)
        {
            this.LivePlayerOrdersByTicketId.Remove(ticket.ID);
            ticket.Complete(PlayerOrderStatus.Cancelled, ReasonPositionClosed, tickContext.TickIndex, tickContext.SimulationTime);
            this.EmitPlayerEvent(ticket, includeBalance: false);
            return;
        }

        ticket.Portfolio.TryReserveShares(ticket.Symbol, _SellableQuantity);
        ticket.ReservationPrice = bandFloor;
        this.SubmitPlayerBookOrder(ticket, OrderSide.Sell, bandFloor, _SellableQuantity, tickContext, newOrders, executedTrades, ref tickBuyVolume, ref tickSellVolume);
    }

    private void EmitPlayerEvent(PlayerOrderTicket ticket, bool includeBalance)
        => this.m_PendingPlayerEvents.Add(new PlayerOrderEvent(
            ticket,
            ticket.ToView(),
            includeBalance
                ? new PortfolioBalance(ticket.Portfolio.PortfolioID, ticket.Portfolio.TotalCashBalance, ticket.Portfolio.RealizedPnL)
                : null));

    // ------------------------------------------------------------------
    // Anchor, sight windows, and snapshots (unchanged mechanics).
    // ------------------------------------------------------------------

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

    #region - - - Nested Types - - -

    private sealed record PlayerCancelCommand(Guid OrderId, Guid UserId);

    #endregion
}
