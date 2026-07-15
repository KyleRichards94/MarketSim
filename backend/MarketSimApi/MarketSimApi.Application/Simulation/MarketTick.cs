namespace MarketSimApi.Application.Simulation;

// One instrument's slice of a frame: the activity (NewOrders/Trades), the current top-of-book
// depth, and the news shock in force on this ticker (null when quiet). Sides are sent as
// strings ("Buy"/"Sell") so the client needs no enum mapping.
public sealed record MarketTick(
    string Symbol,
    string Sector,
    decimal LastPrice,
    IReadOnlyList<OrderView> NewOrders,
    IReadOnlyList<TradeView> Trades,
    IReadOnlyList<PriceLevelView> Bids,
    IReadOnlyList<PriceLevelView> Asks,
    ActiveShockView? ActiveShock);

public sealed record OrderView(long Id, string BotId, string Side, decimal Price, int Quantity);

public sealed record TradeView(decimal Price, int Quantity, string AggressorSide, DateTime ExecutedAt);

public sealed record PriceLevelView(decimal Price, int Quantity);

// The live article + shock metadata for a ticker under an active news shock. Ticker/sector
// placeholders are already resolved. Durations are expressed in SIMULATED seconds.
public sealed record ActiveShockView(
    string Headline,
    string Details,
    string Forecasts,
    string ExpertOpinions,
    string Direction,
    decimal Magnitude,
    int DurationSeconds,
    int RemainingSeconds,
    IReadOnlyDictionary<string, double> FlowOn);

// The engine's output for exactly ONE tick: the sim clock after the tick and every
// instrument's activity. This is what the determinism digest fingerprints.
public sealed record SessionTick(
    DateTime SimTime,
    IReadOnlyList<MarketTick> Instruments);

// What clients actually receive: one or more engine ticks COALESCED into a single broadcast
// frame, so the wire rate stays bounded no matter how fast the session's tick rate runs.
// TicksCovered says how many engine ticks this frame aggregates; TickRateMs echoes the
// session's current pacing so the UI can render the dial.
public sealed record SessionFrame(
    DateTime SimTime,
    int TickRateMs,
    int TicksCovered,
    IReadOnlyList<MarketTick> Instruments);
