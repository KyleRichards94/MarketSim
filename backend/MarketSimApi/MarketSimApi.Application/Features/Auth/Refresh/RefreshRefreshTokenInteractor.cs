using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Auth.Refresh;

public sealed class RefreshRefreshTokenInteractor(
    IRefreshTokenService refreshTokenService,
    IRefreshTokenRepository refreshTokenRepository,
    IUserRepository userRepository,
    IJwtTokenIssuer jwtTokenIssuer) : IRequestHandler<RefreshTokenInputPort, Result<RefreshRefreshTokenResponse>>
{
    #region - - - Fields - - -

    private readonly IRefreshTokenService RefreshTokenService = refreshTokenService;
    private readonly IRefreshTokenRepository RefreshTokenRepository = refreshTokenRepository;
    private readonly IUserRepository UserRepository = userRepository;
    private readonly IJwtTokenIssuer JwtTokenIssuer = jwtTokenIssuer;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<RefreshRefreshTokenResponse>> Handle(RefreshTokenInputPort request, CancellationToken cancellationToken)
    {
        var _RefreshToken = await this.RefreshTokenRepository.FindRefreshTokenByHashedTokenAsync(request.refreshToken, cancellationToken);

        if (_RefreshToken is not null)
        {
            var _User = (await this.UserRepository.FindByIDsAsync([_RefreshToken.UserID], cancellationToken)).FirstOrDefault();
            if (_User is null)
                return Result<RefreshRefreshTokenResponse>.Failure(Error.Unauthorized("marketsim_auth", "refresh token has expired"));

            var _RefreshedRefreshToken = await this.RefreshTokenService.IssueAsync(_User.ID, cancellationToken);

            await this.RefreshTokenRepository.RemoveRefreshToken(_RefreshToken, cancellationToken);

            var _NewAuthToken = this.JwtTokenIssuer.Issue(_User);

            var _Result = new RefreshRefreshTokenResponse(
                _NewAuthToken.Value,
                _NewAuthToken.ExpiresAt,
                _RefreshedRefreshToken.Value,
                _RefreshedRefreshToken.ExpiresAt);

            return _Result;
        }
        return Result<RefreshRefreshTokenResponse>.Failure(Error.Unauthorized("marketsim_auth", "refresh token has expired"));
    }

    #endregion
}
