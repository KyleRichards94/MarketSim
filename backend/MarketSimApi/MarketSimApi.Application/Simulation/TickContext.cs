namespace MarketSimApi.Application.Simulation;

// Everything a single simulation step needs to know. A tick is a FIXED QUANTUM of market
// activity — the same amount of trading happens per tick regardless of how fast ticks are
// paced in wall-time (the session's tick rate) — so market dynamics are speed-invariant.
//
// - SimulationTime: the sim clock after this step.
// - SimulatedSpan: how much simulated calendar time one tick represents. Constant for the
//   whole session (the SessionDefinition's design choice: ~1s for day-trading game-types,
//   a full trading day for portfolio ones). It labels the clock and paces shock calendars —
//   it does NOT scale volume or volatility any more.
// - DriftPressure: the net directional push on this one instrument this tick, in [-1, 1],
//   from sector correlation, news shocks (with flow-on), and the anchor pull.
// - TickIndex: where this step sits on the session's tick timeline — stamps player orders
//   into the order log.
public readonly record struct TickContext(
    DateTime SimulationTime,
    TimeSpan SimulatedSpan,
    double DriftPressure,
    long TickIndex);
