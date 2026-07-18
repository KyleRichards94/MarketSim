using MarketSimApi.Application.Abstractions;

namespace MarketSimApi.Infrastructure.Storage;

// First-cut image store: files on local disk under a configured root (dev default:
// AppData/backplates beside the API project). The design doc flags Azure Blob as the likely
// production home — swapping means one new IImageStore implementation, nothing above changes.
//
// Safety model: refs are GUID file names WE mint at save time; reads/deletes only ever resolve a
// ref of that exact shape inside the root, so caller-supplied traversal ("../web.config") can
// never reach the file system.
public sealed class DiskImageStore : IImageStore
{
    #region - - - Fields - - -

    private readonly string RootPath;

    #endregion

    #region - - - Constructors - - -

    public DiskImageStore(string rootPath)
        => this.RootPath = rootPath;

    #endregion

    #region - - - Methods - - -

    public async Task<string> SaveAsync(byte[] bytes, string extension, CancellationToken ct)
    {
        Directory.CreateDirectory(this.RootPath);

        var _ImageRef = $"{Guid.NewGuid():N}.{extension.TrimStart('.').ToLowerInvariant()}";
        await File.WriteAllBytesAsync(Path.Combine(this.RootPath, _ImageRef), bytes, ct);

        return _ImageRef;
    }

    public async Task<byte[]?> ReadAsync(string imageRef, CancellationToken ct)
    {
        var _FullPath = this.ResolveMintedRef(imageRef);

        return _FullPath is not null && File.Exists(_FullPath)
            ? await File.ReadAllBytesAsync(_FullPath, ct)
            : null;
    }

    public Task DeleteAsync(string imageRef, CancellationToken ct)
    {
        var _FullPath = this.ResolveMintedRef(imageRef);
        if (_FullPath is not null && File.Exists(_FullPath))
            File.Delete(_FullPath);

        return Task.CompletedTask;
    }

    // Only names shaped like the ones SaveAsync mints ("32 hex chars.ext") resolve; anything
    // else — separators, dots, traversal — is rejected before touching the disk.
    private string? ResolveMintedRef(string imageRef)
    {
        var _Parts = imageRef.Split('.');
        if (_Parts.Length != 2 || !Guid.TryParseExact(_Parts[0], "N", out _) || !_Parts[1].All(char.IsAsciiLetterLower))
            return null;

        return Path.Combine(this.RootPath, imageRef);
    }

    #endregion
}
