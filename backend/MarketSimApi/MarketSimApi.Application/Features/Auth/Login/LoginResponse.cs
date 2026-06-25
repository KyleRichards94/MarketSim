namespace MarketSimApi.Application.Features.Auth.Login;

/// <summary>Return surface for the login use case.</summary>
public sealed record LoginResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt);
