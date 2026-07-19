using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetSessionOrders;

public sealed record GetSessionOrdersInputPort(Guid UserId, Guid SessionID) : IRequest<Result<GetSessionOrdersResponse>>;
