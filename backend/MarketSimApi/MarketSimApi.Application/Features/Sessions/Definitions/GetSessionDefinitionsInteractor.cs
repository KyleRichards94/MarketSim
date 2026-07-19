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
        var _Bodies = _Definitions.Select(SessionDefinitionMapping.ToPublicBody).ToList();
        return new GetSessionDefinitionsResponse(_Bodies);
    }

    #endregion
}
