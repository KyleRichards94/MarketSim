using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetSessionOrders
{
    public sealed record GetSessionOrdersInputPort(string UserName, Guid SessionID) : IRequest<Result<GetSessionOrdersResponse>>;
}
