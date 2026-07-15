using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetSessionOrders;

public sealed class GetSessionOrdersInteractor(
    IUserRepository userRepository,
    ISessionPortfolioRepository portfolioRepository,
    IPlayerOrderRepository orderRepository) : IRequestHandler<GetSessionOrdersInputPort, Result<GetSessionOrdersResponse>>
{
    #region - - - Fields - - -

    private readonly IUserRepository UserRepository = userRepository;
    private readonly ISessionPortfolioRepository PortfolioRepository = portfolioRepository;
    private readonly IPlayerOrderRepository OrderRepository = orderRepository;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<GetSessionOrdersResponse>> Handle(GetSessionOrdersInputPort request, CancellationToken cancellationToken)
    {
        var _User = await this.UserRepository.FindByUserNameOrEmailAsync(request.UserName, cancellationToken);
        if (_User is null)
            return Result<GetSessionOrdersResponse>.Failure(new Error(ErrorType.Unauthorized, "orders_user", "The authenticated user no longer exists."));

        var _Portfolio = await this.PortfolioRepository.GetAsync(request.SessionID, _User.ID, cancellationToken);
        if (_Portfolio is null)
            return Result<GetSessionOrdersResponse>.Failure(new Error(ErrorType.NotFound, "portfolio", $"No portfolio exists for session {request.SessionID} — join the session's stream to open one."));

        var _Orders = await this.OrderRepository.ForPortfolioAsync(_Portfolio.ID, cancellationToken);

        var _Bodies = _Orders
            .Select(order => new SessionOrderBody(
                order.ID,
                order.Symbol,
                order.Side.ToString(),
                order.Type.ToString(),
                order.Status.ToString(),
                order.Quantity,
                order.FilledQuantity,
                order.AverageFillPrice,
                order.LimitPrice,
                order.TriggerPrice,
                order.Reason,
                order.PlacedAtTick,
                order.PlacedSimTime,
                order.PlacedAtUtc,
                order.CompletedAtTick,
                order.CompletedSimTime,
                order.CompletedAtUtc))
            .ToList();

        return new GetSessionOrdersResponse(_Portfolio.ID, _Portfolio.SessionID, _Bodies);
    }

    #endregion
}
