using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

/// <summary>The access token and when it expires.</summary>
public sealed record AccessToken(string Value, DateTime ExpiresAt);

/// <summary>Issues signed JWT access tokens. Implemented by Infrastructure.</summary>
public interface IJwtTokenIssuer
{
    AccessToken Issue(User user);
}
