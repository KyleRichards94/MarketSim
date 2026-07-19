namespace MarketSimApi.Application.Simulation;

// Stories released together at a TurnBased turn boundary. Built by the engine (digest-bearing
// arrival); the hub freezes after emitting the matching frame and ships this as "NewsWave".
public sealed record NewsWaveBatch(int TurnIndex, IReadOnlyList<ActiveShockView> Stories);
