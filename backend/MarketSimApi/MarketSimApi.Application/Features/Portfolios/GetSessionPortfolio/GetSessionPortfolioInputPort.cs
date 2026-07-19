using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetSessionPortfolio;

// UserId comes from the caller's JWT uid claim, never from the route.
public sealed record GetSessionPortfolioInputPort(Guid UserId, Guid SessionID) : IRequest<Result<GetSessionPortfolioResponse>>;
