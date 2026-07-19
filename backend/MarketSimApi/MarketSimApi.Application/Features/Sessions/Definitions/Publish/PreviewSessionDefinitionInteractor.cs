using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Publish;

public sealed class PreviewSessionDefinitionInteractor(
    ISessionDefinitionRepository sessionDefinitions,
    INewsEventRepository newsEvents) : IRequestHandler<PreviewSessionDefinitionInputPort, Result<ScenarioFingerprintResponse>>
{
    public Task<Result<ScenarioFingerprintResponse>> Handle(
        PreviewSessionDefinitionInputPort request,
        CancellationToken cancellationToken)
        => FingerprintSessionDefinition.ExecuteAsync(
            request.ID, persist: false, sessionDefinitions, newsEvents, cancellationToken);
}
