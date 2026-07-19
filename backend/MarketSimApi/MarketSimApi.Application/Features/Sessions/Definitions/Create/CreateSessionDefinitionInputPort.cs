using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Create;

// Authors a new game-type. Fingerprints are set on Publish; create yields a draft.
public sealed record CreateSessionDefinitionInputPort(UpsertSessionDefinition Definition) : IRequest<Result<Guid>>;
