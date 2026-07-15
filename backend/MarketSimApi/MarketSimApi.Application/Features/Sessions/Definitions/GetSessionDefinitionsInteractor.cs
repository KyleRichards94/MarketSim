using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions;

public sealed class GetSessionDefinitionsInteractor(ISessionDefinitionRepository sessionDefinitions) : IRequestHandler<GetSessionDefinitionsInputPort, Result<GetSessionDefinitionsResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<GetSessionDefinitionsResponse>> Handle(GetSessionDefinitionsInputPort request, CancellationToken cancellationToken)
    {
        var _Definitions = await this.SessionDefinitions.AllAsync(cancellationToken);

        var _Bodies = _Definitions
            .Select(definition => new SessionDefinitionBody(
                definition.ID,
                definition.Name,
                definition.Description,
                definition.SeedPolicy.ToString(),
                definition.TickRatePolicy.ToString(),
                definition.TickRateMs,
                definition.SimSpanPerTickSeconds,
                definition.DurationPolicy.ToString(),
                definition.TickBudget,
                definition.BaselineDigest))
            .ToList();

        return new GetSessionDefinitionsResponse(_Bodies);
    }

    #endregion
}
