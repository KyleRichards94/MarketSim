namespace MarketSimApi.Application.Simulation.Loading
{
    // The pre-game history handed to every client before it processes live ticks: WarmupTickCount
    // engine ticks fast-tracked at session start, reduced to one compact OHLCV sample per tick
    // per instrument (parallel arrays keep the payload lean — ~500 ticks x 12 instruments ships
    // once, on join). Digest is the SHA-256 chain over the warm-up ticks: two sessions from the
    // same seed MUST present the same value, making the pre-game data verifiably identical.
    public sealed record SessionWarmupView(
        DateTime SimStartTime,
        DateTime SimOpenTime,
        double SimSpanPerTickSeconds,
        int TickCount,
        string Digest,
        IReadOnlyList<InstrumentWarmupView> Instruments);

    // One instrument's warm-up series, index-aligned across the four arrays (element i is tick
    // i+1 of the warm-up). Highs/lows come from each tick's trade prints so the pre-game candles
    // carry real intra-tick travel; volume is the tick's traded quantity.
    public sealed record InstrumentWarmupView(
        string Symbol,
        string Sector,
        IReadOnlyList<decimal> Closes,
        IReadOnlyList<decimal> Highs,
        IReadOnlyList<decimal> Lows,
        IReadOnlyList<int> Volumes);

    // A progress beat broadcast while the warm-up runs, so clients can animate a loading bar
    // with stage callouts instead of staring at a dead grid.
    public sealed record SessionLoadProgressView(
        int Percent,
        string Stage,
        int TicksCompleted,
        int TotalTicks);
}
