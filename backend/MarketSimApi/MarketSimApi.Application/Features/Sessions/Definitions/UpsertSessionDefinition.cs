using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Features.Sessions.Definitions;

// Shared authoring payload for create/update. Bound directly as the HTTP body and nested
// inside Create/Update MediatR ports — one shape, one field list.
public sealed record UpsertSessionDefinition(
    string Name,
    string Description,
    SeedPolicy SeedPolicy,
    long? FixedSeed,
    double SimSpanPerTickSeconds,
    decimal StartingCash,
    int MaxTradesPerRun,
    TickRatePolicy TickRatePolicy,
    int TickRateMs,
    DurationPolicy DurationPolicy,
    int? TickBudget,
    DateTime? SimStartTime,
    IReadOnlyList<string>? UniverseSymbols,
    NewsMode NewsMode,
    int? NewsSpawnIntervalTicks,
    int? TicksPerTurn,
    int? StoriesPerWave,
    ActionWindowMode? ActionWindowMode,
    int? ActionWindowSeconds);
