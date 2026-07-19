using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Create;

// Authors a new game-type from the basics + policy form. Fingerprints (CatalogueHash /
// BaselineDigest) are NOT set here — they are computed when the definition is published
// (see the Publish feature); a freshly created definition is a draft.
public sealed record CreateSessionDefinitionInputPort(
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
    // Ordered asset pool (ticker codes); null => the full static grid.
    IReadOnlyList<string>? UniverseSymbols,
    // News arrival: mode + OpenRandom cadence (null => the classic 120 ticks/shock).
    NewsMode NewsMode,
    int? NewsSpawnIntervalTicks) : IRequest<Result<Guid>>;
