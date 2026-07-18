using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Backplate;

public sealed class UploadBackplateInteractor(
    ISessionDefinitionRepository sessionDefinitions,
    IImageStore imageStore) : IRequestHandler<UploadBackplateInputPort, Result<string>>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;
    private readonly IImageStore ImageStore = imageStore;

    private static readonly Error NotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    private static readonly Error EmptyImage =
        Error.Validation("backplate.empty", "The uploaded image is empty.");

    private static readonly Error TooLarge =
        Error.Validation("backplate.too_large", $"Backplate images are capped at {BackplateRules.MaxBytes / (1024 * 1024)} MB.");

    private static readonly Error UnsupportedFormat =
        Error.Validation("backplate.unsupported_format", "Backplates must be PNG, JPEG, or WebP (checked by content, not file name).");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<string>> Handle(UploadBackplateInputPort request, CancellationToken cancellationToken)
    {
        if (request.Bytes.Length == 0)
            return EmptyImage;
        if (request.Bytes.Length > BackplateRules.MaxBytes)
            return TooLarge;

        var _Extension = BackplateRules.SniffExtension(request.Bytes);
        if (_Extension is null)
            return UnsupportedFormat;

        var _Definition = await this.SessionDefinitions.GetForUpdateAsync(request.ID, cancellationToken);
        if (_Definition is null)
            return NotFound;

        // Save-then-swap: the new file lands first, the row points at it, THEN the old file goes —
        // a crash mid-way leaves an orphaned file, never a definition pointing at nothing.
        var _PreviousRef = _Definition.BackplateImageRef;
        var _NewRef = await this.ImageStore.SaveAsync(request.Bytes, _Extension, cancellationToken);

        _Definition.BackplateImageRef = _NewRef;
        await this.SessionDefinitions.UpdateAsync(_Definition, cancellationToken);

        if (_PreviousRef is not null)
            await this.ImageStore.DeleteAsync(_PreviousRef, cancellationToken);

        return _NewRef;
    }

    #endregion
}
