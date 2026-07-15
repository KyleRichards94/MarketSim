using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetPortfolioHistory
{
    public sealed record GetPortfolioHistoryInputPort(string UserName) : IRequest<Result<GetPortfolioHistoryResponse>>;
}
