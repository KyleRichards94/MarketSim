using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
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
        await this.NewsEventRepository.CreateAsync(NewsEventMapping.CreateFrom(request.Event), cancellationToken);
        return Result.Success();
    }

    #endregion
}
