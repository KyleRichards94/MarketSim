using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Update;

public sealed record UpdateSessionDefinitionInputPort(Guid ID, UpsertSessionDefinition Definition) : IRequest<Result>;
