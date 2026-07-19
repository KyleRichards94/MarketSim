using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Create;

public sealed class CreateSessionDefinitionInteractor(ISessionDefinitionRepository sessionDefinitions) : IRequestHandler<CreateSessionDefinitionInputPort, Result<Guid>>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;

    private static readonly Error NameTaken =
        Error.Conflict("session_definition.name_taken", "A game-type with that name already exists.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<Guid>> Handle(CreateSessionDefinitionInputPort request, CancellationToken cancellationToken)
    {
        if (await this.SessionDefinitions.NameExistsAsync(request.Definition.Name, null, cancellationToken))
            return NameTaken;

        var _Definition = SessionDefinitionMapping.CreateFrom(request.Definition);
        await this.SessionDefinitions.CreateAsync(_Definition, cancellationToken);

        return _Definition.ID;
    }

    #endregion
}
