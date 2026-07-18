using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Backplate;

// Remove a game-type's backplate art (back to the hatch card).
public sealed record ClearBackplateInputPort(Guid ID) : IRequest<Result>;
