using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Backplate;

// Attach (or replace) a game-type's backplate art. Cosmetic — allowed on published games too,
// exactly like a name edit; it can never touch the digest. Returns the new stable ref.
public sealed record UploadBackplateInputPort(Guid ID, byte[] Bytes) : IRequest<Result<string>>;
