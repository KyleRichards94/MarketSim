using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetPortfolioSnapshots;

public sealed class GetPortfolioSnapshotsInteractor(IUserRepository userRepository, ISessionPortfolioRepository portfolioRepository) : IRequestHandler<GetPortfolioSnapshotsInputPort, Result<GetPortfolioSnapshotsResponse>>
{
    #region - - - Fields - - -

    private readonly IUserRepository UserRepository = userRepository;
    private readonly ISessionPortfolioRepository PortfolioRepository = portfolioRepository;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<GetPortfolioSnapshotsResponse>> Handle(GetPortfolioSnapshotsInputPort request, CancellationToken cancellationToken)
    {
        var _User = await this.UserRepository.FindByUserNameOrEmailAsync(request.UserName, cancellationToken);
        if (_User is null)
            return Result<GetPortfolioSnapshotsResponse>.Failure(new Error(ErrorType.Unauthorized, "portfolio_user", "The authenticated user no longer exists."));

        var _Portfolio = await this.PortfolioRepository.GetAsync(request.SessionID, _User.ID, cancellationToken);
        if (_Portfolio is null)
            return Result<GetPortfolioSnapshotsResponse>.Failure(new Error(ErrorType.NotFound, "portfolio", $"No portfolio exists for session {request.SessionID} — join the session's stream to open one."));

        var _Snapshots = await this.PortfolioRepository.SnapshotsAsync(_Portfolio.ID, cancellationToken);

        var _Bodies = _Snapshots
            .Select(snapshot => new PortfolioSnapshotBody(
                snapshot.TickIndex,
                snapshot.SimTime,
                snapshot.CapturedAt,
                snapshot.Cash,
                snapshot.Equity,
                snapshot.RealizedPnL,
                snapshot.PositionsJson))
            .ToList();

        return new GetPortfolioSnapshotsResponse(_Portfolio.ID, _Portfolio.SessionID, _Bodies);
    }

    #endregion
}
