using MarketSimApi.Application.Simulation;

namespace MarketSimApi.Application.Sessions;

// Wire payload for "NewsWave": a TurnBased batch at a turn boundary. Action-window fields are
// hub pacing (not fingerprinted); stories are the engine's just-spawned ActiveShock views.
public sealed record NewsWaveEvent(
    int turnIndex,
    int? totalTurns,
    string actionWindowMode,
    int? actionWindowSeconds,
    IReadOnlyList<ActiveShockView> stories);
