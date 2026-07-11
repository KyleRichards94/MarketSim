using System.Text.Json;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.News.Create;

public sealed class CreateNewsEventInteractor(INewsEventRepository newsEventRepository) : IRequestHandler<CreateNewsEventInputPort, Result>
{
    #region - - - Fields - - -

    private readonly INewsEventRepository NewsEventRepository = newsEventRepository;

    #endregion

    #region - - - Methods - - -

    public async Task<Result> Handle(CreateNewsEventInputPort request, CancellationToken cancellationToken)
    {
        var _NewsEvent = new NewsEvent
        {
            ID = Guid.NewGuid(),
            Sector = request.Sector,
            Headline = request.Headline,
            Details = request.Details,
            Forecasts = request.Forecasts,
            ExpertOpinions = request.ExpertOpinions,
            Direction = request.Direction,
            Magnitude = request.Magnitude,
            DurationSeconds = request.DurationSeconds,
            FlowOn = JsonSerializer.Serialize(request.FlowOn),
        };

        await this.NewsEventRepository.CreateAsync(_NewsEvent, cancellationToken);

        return Result.Success();
    }

    #endregion
}
