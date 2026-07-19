using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Publish;

public sealed class PublishSessionDefinitionInteractor(
    ISessionDefinitionRepository sessionDefinitions,
    INewsEventRepository newsEvents) : IRequestHandler<PublishSessionDefinitionInputPort, Result<ScenarioFingerprintResponse>>
{
    public Task<Result<ScenarioFingerprintResponse>> Handle(
        PublishSessionDefinitionInputPort request,
        CancellationToken cancellationToken)
        => FingerprintSessionDefinition.ExecuteAsync(
            request.ID, persist: true, sessionDefinitions, newsEvents, cancellationToken);
}
