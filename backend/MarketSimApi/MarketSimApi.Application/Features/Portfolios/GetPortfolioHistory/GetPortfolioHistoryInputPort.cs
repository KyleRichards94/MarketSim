using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetPortfolioHistory;

public sealed record GetPortfolioHistoryInputPort(Guid UserId) : IRequest<Result<GetPortfolioHistoryResponse>>;
