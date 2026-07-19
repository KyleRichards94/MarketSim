using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Start
{
    // Start a run of the given game-type; null falls back to ad-hoc free play defaults.
    public sealed record StartSessionInputPort(Guid? DefinitionID = null, string UserName = "") : IRequest<Result<StartSessionResponse>>;
}
