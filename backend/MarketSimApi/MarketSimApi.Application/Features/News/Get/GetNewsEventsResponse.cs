namespace MarketSimApi.Application.Features.News.Get;

public sealed record GetNewsEventsResponse(IReadOnlyList<NewsEventResponseBody> newsEvents);

public sealed record NewsEventResponseBody(
    Guid id,
    string sector,
    string headline,
    string details,
    string forecasts,
    string expertOpinions,
    string direction,
    decimal magnitude,
    int durationSeconds,
    IReadOnlyDictionary<string, double> flowOn);
