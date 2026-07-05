namespace MarketSimApi.Application.Implementations;

/// <summary>
/// JWT settings bound from the "Jwt" configuration section. Non-secret values
/// (Issuer/Audience/ExpiryMinutes) live in appsettings; SigningKey is supplied by a
/// secure source per environment (user-secrets locally, env var / vault in prod) and
/// must never be committed.
/// </summary>
public sealed class JwtOptions
{
    #region - - - Fields - - -

    public const string SectionName = "Jwt";

    #endregion

    #region - - - Properties - - -

    public string Issuer { get; init; } = default!;
    public string Audience { get; init; } = default!;
    public string SigningKey { get; init; } = default!;
    public int ExpiryMinutes { get; init; } = 15;

    #endregion
}
