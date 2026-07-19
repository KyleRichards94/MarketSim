using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Update;

public sealed record UpdateSessionDefinitionInputPort(
    Guid ID,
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
    int? NewsSpawnIntervalTicks) : IRequest<Result>;
