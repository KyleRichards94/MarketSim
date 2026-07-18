using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Publish;

// Publishes a game-type: for a fixed-seed scenario, runs the headless warm-up and persists the
// CatalogueHash + BaselineDigest onto the definition (the fairness fingerprints). Returns the
// resulting fingerprint + opening tape.
public sealed record PublishSessionDefinitionInputPort(Guid ID) : IRequest<Result<ScenarioFingerprintResponse>>;
