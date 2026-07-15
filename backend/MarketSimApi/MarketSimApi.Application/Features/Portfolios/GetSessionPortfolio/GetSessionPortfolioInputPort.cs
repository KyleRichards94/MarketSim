using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetSessionPortfolio
{
    // UserName comes from the caller's token (the NameIdentifier claim), never from the route —
    // a user can only ever read their own portfolio.
    public sealed record GetSessionPortfolioInputPort(string UserName, Guid SessionID) : IRequest<Result<GetSessionPortfolioResponse>>;
}
