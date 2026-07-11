using System.Text.Json;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.News.Get;

public sealed class GetNewsEventsInteractor(INewsEventRepository newsEventRepository) : IRequestHandler<GetNewsEventsInputPort, Result<GetNewsEventsResponse>>
{
    #region - - - Fields - - -

    private readonly INewsEventRepository NewsEventRepository = newsEventRepository;

    private static Error NoneFound(string args) => Error.NotFound("news_events.not_found", args);

    #endregion

    #region - - - Methods - - -

    public async Task<Result<GetNewsEventsResponse>> Handle(GetNewsEventsInputPort request, CancellationToken cancellationToken)
    {
        IReadOnlyList<NewsEvent> _Events;
        if (request.ID.HasValue)
        {
            var _Event = await this.NewsEventRepository.GetAsync(request.ID.Value, cancellationToken);
            _Events = _Event is null ? Array.Empty<NewsEvent>() : [_Event];
        }
        else if (!string.IsNullOrWhiteSpace(request.Sector))
            _Events = await this.NewsEventRepository.BySectorAsync(request.Sector, cancellationToken);
        else
            _Events = await this.NewsEventRepository.AllAsync(cancellationToken);

        if (_Events.Count == 0)
            return NoneFound($"No news events matched (id: {request.ID}, sector: {request.Sector}).");

        return new GetNewsEventsResponse(_Events.Select(ToBody).ToList());
    }

    private static NewsEventResponseBody ToBody(NewsEvent newsEvent)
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
            JsonSerializer.Deserialize<Dictionary<string, double>>(newsEvent.FlowOn) ?? new());

    #endregion
}
