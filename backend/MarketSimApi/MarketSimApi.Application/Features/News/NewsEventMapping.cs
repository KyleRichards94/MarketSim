using System.Text.Json;
using MarketSimApi.Application.Features.News.Get;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Features.News;

// FlowOn JSON + entity apply/project in one place (Create/Update/Get + ShockTemplate).
public static class NewsEventMapping
{
    public static string SerializeFlowOn(IReadOnlyDictionary<string, double> flowOn)
        => JsonSerializer.Serialize(flowOn);

    public static IReadOnlyDictionary<string, double> ParseFlowOn(string? flowOnJson)
        => string.IsNullOrWhiteSpace(flowOnJson)
            ? new Dictionary<string, double>()
            : JsonSerializer.Deserialize<Dictionary<string, double>>(flowOnJson) ?? new();

    public static void ApplyUpsert(NewsEvent newsEvent, UpsertNewsEvent upsert)
    {
        newsEvent.Sector = upsert.Sector;
        newsEvent.Headline = upsert.Headline;
        newsEvent.Details = upsert.Details;
        newsEvent.Forecasts = upsert.Forecasts;
        newsEvent.ExpertOpinions = upsert.ExpertOpinions;
        newsEvent.Direction = upsert.Direction;
        newsEvent.Magnitude = upsert.Magnitude;
        newsEvent.DurationSeconds = upsert.DurationSeconds;
        newsEvent.FlowOn = SerializeFlowOn(upsert.FlowOn);
    }

    public static NewsEvent CreateFrom(UpsertNewsEvent upsert)
    {
        var _Event = new NewsEvent
        {
            ID = Guid.NewGuid(),
            Sector = upsert.Sector,
            Headline = upsert.Headline,
            Details = upsert.Details,
            Forecasts = upsert.Forecasts,
            ExpertOpinions = upsert.ExpertOpinions,
            FlowOn = SerializeFlowOn(upsert.FlowOn),
        };
        ApplyUpsert(_Event, upsert);
        return _Event;
    }

    public static NewsEventResponseBody ToBody(NewsEvent newsEvent)
        => new(
            newsEvent.ID,
            newsEvent.Sector,
            newsEvent.Headline,
            newsEvent.Details,
            newsEvent.Forecasts,
            newsEvent.ExpertOpinions,
            newsEvent.Direction.ToString(),
            newsEvent.Magnitude,
            newsEvent.DurationSeconds,
            ParseFlowOn(newsEvent.FlowOn));
}
