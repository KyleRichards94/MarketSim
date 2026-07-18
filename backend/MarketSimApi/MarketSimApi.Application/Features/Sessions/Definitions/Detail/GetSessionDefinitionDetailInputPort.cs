using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Detail;

// The ADMIN read of one definition — everything the builder needs to round-trip an edit,
// including the authoring inputs the public catalogue deliberately withholds (see the response).
public sealed record GetSessionDefinitionDetailInputPort(Guid ID) : IRequest<Result<SessionDefinitionDetailResponse>>;
