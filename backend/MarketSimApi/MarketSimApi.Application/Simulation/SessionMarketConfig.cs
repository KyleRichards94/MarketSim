using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation;

// Everything a SessionMarket needs to come up reproducibly, resolved from the run's
// TradingSession row (which snapshotted its SessionDefinition's policies at start):
// - ScenarioSeed drives every random stream — same seed, same market.
// - SimulationStartTime is the fixed sim-clock epoch (never wall-clock for seeded runs).
// - InitialSpeedLevel is the speed the market opens at; whether it may change afterwards is the
//   session's speed policy, enforced above the market (the hub rejects SetSpeed when locked).
public sealed record SessionMarketConfig(
    SimulationSeed ScenarioSeed,
    DateTime SimulationStartTime,
    int InitialSpeedLevel);
