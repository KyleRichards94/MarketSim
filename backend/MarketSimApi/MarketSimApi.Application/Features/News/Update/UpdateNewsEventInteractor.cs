using System.Text.Json;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.News.Update;

public sealed class UpdateNewsEventInteractor(INewsEventRepository newsEventRepository) : IRequestHandler<UpdateNewsEventInputPort, Result>
{
    #region - - - Fields - - -

    private readonly INewsEventRepository NewsEventRepository = newsEventRepository;

    private static readonly Error NotFound =
        Error.NotFound("news_event.not_found", "No news event exists with the provided ID.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result> Handle(UpdateNewsEventInputPort request, CancellationToken cancellationToken)
    {
        var _Event = await this.NewsEventRepository.GetAsync(request.ID, cancellationToken);

        if (_Event is null)
            return Result.Failure(NotFound);

        _Event.Sector = request.Sector;
        _Event.Headline = request.Headline;
        _Event.Details = request.Details;
        _Event.Forecasts = request.Forecasts;
        _Event.ExpertOpinions = request.ExpertOpinions;
        _Event.Direction = request.Direction;
        _Event.Magnitude = request.Magnitude;
        _Event.DurationSeconds = request.DurationSeconds;
        _Event.FlowOn = JsonSerializer.Serialize(request.FlowOn);

        await this.NewsEventRepository.UpdateAsync(_Event, cancellationToken);

        return Result.Success();
    }

    #endregion
}
