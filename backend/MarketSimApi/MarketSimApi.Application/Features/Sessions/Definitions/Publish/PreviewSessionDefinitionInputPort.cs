using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Publish;

// Dry-run: computes the same fingerprint + opening tape as Publish but persists nothing — "this
// is the exact market players will face" before committing.
public sealed record PreviewSessionDefinitionInputPort(Guid ID) : IRequest<Result<ScenarioFingerprintResponse>>;
