using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation;

// Everything a SessionMarket needs to come up reproducibly, resolved from the run's
// TradingSession row (which snapshotted its SessionDefinition's policies at start):
// - ScenarioSeed drives every random stream — same seed, same market.
// - SimulationStartTime is the fixed sim-clock epoch (never wall-clock for seeded runs).
// - SimSpanPerTick is the fixed simulated time one tick represents (the definition's design
//   choice). The market path is a pure function of (seed, span, tick index) — the wall-clock
//   TICK RATE is pacing only, lives above the market (in the hub), and can never affect it.
public sealed record SessionMarketConfig(
    SimulationSeed ScenarioSeed,
    DateTime SimulationStartTime,
    TimeSpan SimSpanPerTick);
