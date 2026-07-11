namespace MarketSimApi.Application.Simulation;

// Everything a single simulation step needs to know. The time fields are shared by every
// instrument on the tick; DriftPressure is per-instrument — the net directional push on this
// one stock this tick from sector correlation and any active news shocks (flow-on included),
// expressed in [-1, 1] (positive = upward pressure).
//
// - SimulatedSpan  : how much simulated time this tick represents.
// - VolumeScale    : grows linearly with the span (a fast tick trades proportionally more).
// - VolatilityScale: grows with sqrt(span) (Brownian — a longer span allows a wider move).
public readonly record struct TickContext(
    DateTime SimulationTime,
    TimeSpan SimulatedSpan,
    double VolumeScale,
    double VolatilityScale,
    double DriftPressure);
