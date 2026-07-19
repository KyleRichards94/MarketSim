using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetSessionPortfolio;

public sealed class GetSessionPortfolioInteractor(ISessionPortfolioRepository portfolioRepository) : IRequestHandler<GetSessionPortfolioInputPort, Result<GetSessionPortfolioResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionPortfolioRepository PortfolioRepository = portfolioRepository;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<GetSessionPortfolioResponse>> Handle(GetSessionPortfolioInputPort request, CancellationToken cancellationToken)
    {
        var _Portfolio = await this.PortfolioRepository.GetAsync(request.SessionID, request.UserId, cancellationToken);
        if (_Portfolio is null)
            return Result<GetSessionPortfolioResponse>.Failure(new Error(ErrorType.NotFound, "portfolio", $"No portfolio exists for session {request.SessionID} — join the session's stream to open one."));

        return new GetSessionPortfolioResponse(
            _Portfolio.ID,
            _Portfolio.SessionID,
            _Portfolio.StartingCash,
            _Portfolio.Cash,
            _Portfolio.RealizedPnL,
            _Portfolio.CreatedAt);
    }

    #endregion
}
