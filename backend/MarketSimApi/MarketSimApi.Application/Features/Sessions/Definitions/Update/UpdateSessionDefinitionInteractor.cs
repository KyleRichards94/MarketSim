using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Update;

public sealed class UpdateSessionDefinitionInteractor(ISessionDefinitionRepository sessionDefinitions) : IRequestHandler<UpdateSessionDefinitionInputPort, Result>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;

    private static readonly Error NotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    private static readonly Error NameTaken =
        Error.Conflict("session_definition.name_taken", "A game-type with that name already exists.");

    // Once published, BaselineDigest is a fairness contract — market inputs lock; cosmetic/pacing stay editable.
    private static readonly Error PublishedImmutable =
        Error.Conflict(
            "session_definition.published_immutable",
            "This game-type is published; its market inputs are locked. Only the name, description, and tick-rate pacing can change — create a new game-type to alter the market.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result> Handle(UpdateSessionDefinitionInputPort request, CancellationToken cancellationToken)
    {
        var _Definition = await this.SessionDefinitions.GetForUpdateAsync(request.ID, cancellationToken);

        if (_Definition is null)
            return Result.Failure(NotFound);

        if (await this.SessionDefinitions.NameExistsAsync(request.Definition.Name, request.ID, cancellationToken))
            return Result.Failure(NameTaken);

        if (_Definition.BaselineDigest is not null && SessionDefinitionMapping.MarketInputsChanged(_Definition, request.Definition))
            return Result.Failure(PublishedImmutable);

        SessionDefinitionMapping.ApplyUpsert(_Definition, request.Definition);
        await this.SessionDefinitions.UpdateAsync(_Definition, cancellationToken);

        return Result.Success();
    }

    #endregion
}
