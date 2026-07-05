using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

/// <summary>The raw refresh token handed to the client, plus its expiry.</summary>
public sealed record IssuedRefreshToken(string Value, DateTime ExpiresAt);

/// <summary>
/// Issues refresh tokens. Generates an opaque random value, stores only its hash
/// (Base64HashCode), and returns the raw value to the caller. Implemented by Implementations.
/// </summary>
public interface IRefreshTokenService
{
    Task<IssuedRefreshToken> IssueAsync(Guid userId, CancellationToken ct);
    Task<IssuedRefreshToken> RefreshAsync(RefreshToken token, CancellationToken ct);
}
