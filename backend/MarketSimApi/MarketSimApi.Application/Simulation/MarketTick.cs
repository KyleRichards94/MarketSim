namespace MarketSimApi.Application.Simulation;

// One instrument's slice of a session frame: the activity this tick (NewOrders/Trades), the
// current top-of-book depth, and the news shock in force on this ticker (null when quiet).
// Sides are sent as strings ("Buy"/"Sell") so the client needs no enum mapping.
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
// placeholders are already resolved. RemainingSeconds counts down in simulated time.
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

// The whole session broadcast each tick: the simulation clock, the current speed dial, and a
// snapshot of every instrument (the 4x3 grid). SimTime races ahead of wall-clock as the speed
// ramps up — one frame may advance a whole trading day.
public sealed record SessionTick(
    DateTime SimTime,
    int SpeedLevel,
    string SpeedLabel,
    IReadOnlyList<MarketTick> Instruments);
