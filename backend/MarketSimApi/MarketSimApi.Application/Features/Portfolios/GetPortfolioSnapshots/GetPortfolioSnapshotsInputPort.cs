using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Portfolios.GetPortfolioSnapshots
{
    public sealed record GetPortfolioSnapshotsInputPort(string UserName, Guid SessionID) : IRequest<Result<GetPortfolioSnapshotsResponse>>;
}
