using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Detail;

public sealed class GetSessionDefinitionDetailInteractor(ISessionDefinitionRepository sessionDefinitions)
    : IRequestHandler<GetSessionDefinitionDetailInputPort, Result<SessionDefinitionDetailResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;

    private static readonly Error NotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<SessionDefinitionDetailResponse>> Handle(GetSessionDefinitionDetailInputPort request, CancellationToken cancellationToken)
    {
        var _Definition = await this.SessionDefinitions.GetAsync(request.ID, cancellationToken);
        if (_Definition is null)
            return NotFound;

        return SessionDefinitionMapping.ToAdminDetail(_Definition);
    }

    #endregion
}
