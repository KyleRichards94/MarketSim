using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Start
{
    public sealed record StartSessionInputPort() : IRequest<Result<StartSessionResponse>>;
}
