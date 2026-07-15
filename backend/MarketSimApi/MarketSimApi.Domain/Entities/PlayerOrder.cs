namespace MarketSimApi.Domain.Entities;

// One player order in one session — the persisted ORDER LOG row. Every order a user places
// (market, limit, stop-loss, take-profit) gets exactly one row that is upserted as its status
// advances, so the table doubles as the anti-cheat ActionLog: PlacedAtTick/CompletedAtTick pin
// each action to the session's deterministic tick timeline, which is all a headless re-run
// needs to re-derive a score from the seed.
//
// SessionID/UserID are denormalised copies of the portfolio's identity — kept queryable
// without a join (and without a second cascade path onto TradingSessions).
public class PlayerOrder
{
    #region - - - Properties - - -

    public Guid ID { get; set; }
    public Guid PortfolioID { get; set; }
    public Guid SessionID { get; set; }
    public Guid UserID { get; set; }

    public string Symbol { get; set; } = string.Empty;
    public PlayerOrderSide Side { get; set; }
    public PlayerOrderType Type { get; set; }
    public PlayerOrderStatus Status { get; set; }

    // What was asked for vs what actually executed. AverageFillPrice is the volume-weighted
    // price across every level the fill walked (null until something fills).
    public int Quantity { get; set; }
    public int FilledQuantity { get; set; }
    public decimal? AverageFillPrice { get; set; }

    // Type-specific prices: the cap/floor for Limit orders, the watch price for stop types.
    public decimal? LimitPrice { get; set; }
    public decimal? TriggerPrice { get; set; }

    // Why a terminal state was reached when it wasn't a plain fill ("insufficient funds",
    // "cancelled by user", "session ended", ...). Null for clean fills and working orders.
    public string? Reason { get; set; }

    // Placement and completion, each pinned three ways: tick index (the deterministic replay
    // key), simulated clock (where it sits on the market calendar), and wall clock (audit).
    public long PlacedAtTick { get; set; }
    public DateTime PlacedSimTime { get; set; }
    public DateTime PlacedAtUtc { get; set; }
    public long? CompletedAtTick { get; set; }
    public DateTime? CompletedSimTime { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    #endregion
}

public enum PlayerOrderSide
{
    Buy = 0,
    Sell = 1,
}

public enum PlayerOrderType
{
    // Fill now at the book's prices, whatever they are.
    Market = 0,

    // Fill only at LimitPrice or better; the unfilled remainder keeps working.
    Limit = 1,

    // Sell trigger armed BELOW the market: fires when last price falls to TriggerPrice.
    StopLoss = 2,

    // Sell trigger armed ABOVE the market: fires when last price rises to TriggerPrice.
    TakeProfit = 3,
}

public enum PlayerOrderStatus
{
    // Live: resting limit orders and armed stop/take-profit triggers.
    Working = 0,

    // Terminal: every requested share executed.
    Filled = 1,

    // Terminal: some shares executed, the rest could not be (liquidity ran out) — see Reason.
    PartiallyFilled = 2,

    // Terminal: withdrawn before completion (by the user, or by session teardown).
    Cancelled = 3,

    // Terminal: refused validation before anything executed — see Reason.
    Rejected = 4,
}
