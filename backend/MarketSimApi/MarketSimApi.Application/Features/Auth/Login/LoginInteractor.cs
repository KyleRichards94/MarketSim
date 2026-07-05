using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Auth.Login;

public sealed class LoginInteractor(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IJwtTokenIssuer jwt,
    IRefreshTokenService refreshTokens) : IRequestHandler<LoginInputPort, Result<LoginResponse>>
{
    #region - - - Fields - - -

    private readonly IUserRepository Users = users;
    private readonly IPasswordHasher PasswordHasher = passwordHasher;
    private readonly IJwtTokenIssuer Jwt = jwt;
    private readonly IRefreshTokenService RefreshTokens = refreshTokens;

    private static readonly Error InvalidCredentials = Error.Unauthorized("auth.invalid_credentials", "Invalid username or password.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<LoginResponse>> Handle(LoginInputPort command, CancellationToken ct)
    {
        var _User = await this.Users.FindByUserNameOrEmailAsync(command.UserNameOrEmail, ct);

        if (_User?.PasswordHash is null || !this.PasswordHasher.Verify(command.Password, _User.PasswordHash))
            return InvalidCredentials;

        var _Token = this.Jwt.Issue(_User);
        var _RefreshToken = await this.RefreshTokens.IssueAsync(_User.ID, ct);

        return new LoginResponse(_Token.Value, _Token.ExpiresAt, _RefreshToken.Value, _RefreshToken.ExpiresAt);
    }

    #endregion
}
