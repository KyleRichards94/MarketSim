using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetPortfolioHistory;

public sealed class GetPortfolioHistoryInteractor(ISessionPortfolioRepository portfolioRepository) : IRequestHandler<GetPortfolioHistoryInputPort, Result<GetPortfolioHistoryResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionPortfolioRepository PortfolioRepository = portfolioRepository;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<GetPortfolioHistoryResponse>> Handle(GetPortfolioHistoryInputPort request, CancellationToken cancellationToken)
    {
        var _History = await this.PortfolioRepository.HistoryAsync(request.UserId, cancellationToken);

        var _Bodies = _History
            .Select(entry => new PortfolioHistoryBody(
                entry.Portfolio.ID,
                entry.Portfolio.SessionID,
                entry.SessionStartedAt,
                entry.DefinitionName,
                entry.Portfolio.StartingCash,
                entry.Portfolio.Cash,
                entry.Portfolio.RealizedPnL,
                entry.LastEquity,
                entry.LastTickIndex,
                entry.Portfolio.CreatedAt))
            .ToList();

        return new GetPortfolioHistoryResponse(_Bodies);
    }

    #endregion
}
