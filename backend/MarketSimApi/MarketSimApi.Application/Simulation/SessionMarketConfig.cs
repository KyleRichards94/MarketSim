using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation;

// Everything a SessionMarket needs to come up reproducibly, resolved from the run's
// TradingSession row (which snapshotted its SessionDefinition's policies at start):
// - ScenarioSeed drives every random stream — same seed, same market.
// - SimulationStartTime is the fixed sim-clock epoch (never wall-clock for seeded runs).
// - SimSpanPerTick is the fixed simulated time one tick represents (the definition's design
//   choice). The BASELINE market path is a pure function of (seed, span, tick index) — the
//   wall-clock TICK RATE is pacing only, lives above the market (in the hub), and can never
//   affect it.
// - BotMix is the population recipe; null means BotMix.Default. Like the news catalogue,
//   the mix is part of the scenario — a per-definition mix becomes possible by resolving it
//   here when SessionDefinition grows that knob.
// - Universe is the definition's ordered asset pool; null means the full static 4x3 grid. The
//   selected set and its order are engine inputs (they seed per-symbol streams), so they shape
//   the market path and the baseline digest.
// - NewsPolicy is how news ARRIVES (mode + spawn cadence); null means the classic continuous
//   tape (NewsArrivalPolicy.Default). Arrival shapes the path, so it too is a digest input —
//   delivery pacing (pauses/slow-mo) stays in the hub and never appears here.
public sealed record SessionMarketConfig(
    SimulationSeed ScenarioSeed,
    DateTime SimulationStartTime,
    TimeSpan SimSpanPerTick,
    BotMix? BotMix = null,
    IReadOnlyList<TradingSymbol>? Universe = null,
    NewsArrivalPolicy? NewsPolicy = null);
