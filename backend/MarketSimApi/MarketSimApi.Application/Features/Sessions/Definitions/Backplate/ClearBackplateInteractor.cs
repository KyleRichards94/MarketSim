using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Backplate;

public sealed class ClearBackplateInteractor(
    ISessionDefinitionRepository sessionDefinitions,
    IImageStore imageStore) : IRequestHandler<ClearBackplateInputPort, Result>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;
    private readonly IImageStore ImageStore = imageStore;

    private static readonly Error NotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result> Handle(ClearBackplateInputPort request, CancellationToken cancellationToken)
    {
        var _Definition = await this.SessionDefinitions.GetForUpdateAsync(request.ID, cancellationToken);
        if (_Definition is null)
            return Result.Failure(NotFound);

        var _PreviousRef = _Definition.BackplateImageRef;
        if (_PreviousRef is null)
            return Result.Success(); // already clear — idempotent

        _Definition.BackplateImageRef = null;
        await this.SessionDefinitions.UpdateAsync(_Definition, cancellationToken);
        await this.ImageStore.DeleteAsync(_PreviousRef, cancellationToken);

        return Result.Success();
    }

    #endregion
}
