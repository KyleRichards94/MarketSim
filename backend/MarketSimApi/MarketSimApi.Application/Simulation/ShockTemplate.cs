using System.Text.Json;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Simulation;

// A shock template as the simulation sees it: the DB NewsEvent with its FlowOn JSON parsed and
// its direction reduced to a sign. The engine only ever works with this pure shape; mapping
// from the persisted entity happens once, at the composition boundary (the hub loads the
// catalogue server-side and hands these in — the frontend never fetches events at runtime).
public sealed record ShockTemplate(
    Guid Id,
    string Sector,
    string Headline,
    string Details,
    string Forecasts,
    string ExpertOpinions,
    int DirectionSign,
    decimal Magnitude,
    int DurationSeconds,
    IReadOnlyDictionary<string, double> SectorFlowOn)
{
    #region - - - Methods - - -

    public static ShockTemplate FromEntity(NewsEvent newsEvent)
        => new(
            newsEvent.ID,
            newsEvent.Sector,
            newsEvent.Headline,
            newsEvent.Details,
            newsEvent.Forecasts,
            newsEvent.ExpertOpinions,
            (int)newsEvent.Direction,
            newsEvent.Magnitude,
            newsEvent.DurationSeconds,
            JsonSerializer.Deserialize<Dictionary<string, double>>(newsEvent.FlowOn) ?? new());

    #endregion
}
