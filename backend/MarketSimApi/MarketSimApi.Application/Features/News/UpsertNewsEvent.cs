using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Features.News;

// Shared authoring payload for news create/update. Bound as the HTTP body and nested in ports.
public sealed record UpsertNewsEvent(
    string Sector,
    string Headline,
    string Details,
    string Forecasts,
    string ExpertOpinions,
    ShockDirection Direction,
    decimal Magnitude,
    int DurationSeconds,
    IReadOnlyDictionary<string, double> FlowOn);
