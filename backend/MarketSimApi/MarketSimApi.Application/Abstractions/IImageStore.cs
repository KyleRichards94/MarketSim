namespace MarketSimApi.Application.Abstractions;

// Byte storage for uploaded art (backplates today). The store owns naming: callers hand in bytes
// + an extension and get back the stable ref (a server-generated file name) the definition holds.
// Refs are opaque to callers — only names the store minted are ever readable back, which is what
// makes serving them safe (no caller-supplied paths reach the file system).
public interface IImageStore
{
    // Persists the bytes and returns the stable ref (e.g. "3f2a…c1.png").
    Task<string> SaveAsync(byte[] bytes, string extension, CancellationToken ct);

    // Resolves a ref to its bytes; null when the ref is unknown or not one the store minted.
    Task<byte[]?> ReadAsync(string imageRef, CancellationToken ct);

    // Removes a ref's bytes; unknown refs no-op (the definition column is the source of truth).
    Task DeleteAsync(string imageRef, CancellationToken ct);
}
