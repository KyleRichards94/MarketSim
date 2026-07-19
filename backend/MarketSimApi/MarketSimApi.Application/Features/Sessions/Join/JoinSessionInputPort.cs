using MarketSimApi.Application.Common;
using MarketSimApi.Application.Sessions;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Join;

public sealed record JoinSessionInputPort(Guid SessionId, string UserName = "") : IRequest<Result<SessionRun>>;
