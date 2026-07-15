using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetPortfolioHistory;

public sealed class GetPortfolioHistoryInteractor(IUserRepository userRepository, ISessionPortfolioRepository portfolioRepository) : IRequestHandler<GetPortfolioHistoryInputPort, Result<GetPortfolioHistoryResponse>>
{
    #region - - - Fields - - -

    private readonly IUserRepository UserRepository = userRepository;
    private readonly ISessionPortfolioRepository PortfolioRepository = portfolioRepository;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<GetPortfolioHistoryResponse>> Handle(GetPortfolioHistoryInputPort request, CancellationToken cancellationToken)
    {
        var _User = await this.UserRepository.FindByUserNameOrEmailAsync(request.UserName, cancellationToken);
        if (_User is null)
            return Result<GetPortfolioHistoryResponse>.Failure(new Error(ErrorType.Unauthorized, "portfolio_user", "The authenticated user no longer exists."));

        var _History = await this.PortfolioRepository.HistoryAsync(_User.ID, cancellationToken);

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
