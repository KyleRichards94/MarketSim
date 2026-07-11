using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions
{
    public sealed record GetSessionDefinitionsInputPort() : IRequest<Result<GetSessionDefinitionsResponse>>;
}
