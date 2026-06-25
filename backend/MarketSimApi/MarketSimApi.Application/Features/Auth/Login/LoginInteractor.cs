using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Auth.Login;

public sealed class LoginInteractor : IRequestHandler<LoginInputPort, Result<LoginResponse>>
{

    private readonly IUserRepository Users;
    private readonly IPasswordHasher PasswordHasher;
    private readonly IJwtTokenIssuer Jwt;
    private readonly IRefreshTokenService RefreshTokens;

    public LoginInteractor(IUserRepository users,
        IPasswordHasher passwordHasher,
        IJwtTokenIssuer jwt,
        IRefreshTokenService refreshTokens)
    {
        Users = users;
        PasswordHasher = passwordHasher;
        Jwt = jwt;
        RefreshTokens = refreshTokens;
    }

    private static readonly Error InvalidCredentials = Error.Unauthorized("auth.invalid_credentials", "Invalid username or password.");

    public async Task<Result<LoginResponse>> Handle(LoginInputPort command, CancellationToken ct)
    {
        var _User = await this.Users.FindByUserNameOrEmailAsync(command.UserNameOrEmail, ct);

        if (_User?.PasswordHash is null || !PasswordHasher.Verify(command.Password, _User.PasswordHash))
            return InvalidCredentials;

        var _Token = Jwt.Issue(_User);
        var _RefreshToken = await RefreshTokens.IssueAsync(_User.ID, ct);

        return new LoginResponse(_Token.Value, _Token.ExpiresAt, _RefreshToken.Value, _RefreshToken.ExpiresAt);
    }

}
