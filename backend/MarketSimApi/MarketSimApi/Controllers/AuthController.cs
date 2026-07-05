using MarketSimApi.Application.Features.Auth.Login;
using MarketSimApi.Application.Features.Auth.Refresh;
using MarketSimApi.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(ISender sender) : ControllerBase
{
    #region - - - Fields - - -

    private readonly ISender Sender = sender;

    #endregion

    #region - - - Methods - - -

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(
            new LoginInputPort(request.UserNameOrEmail, request.Password), ct);

        return _Result.ToActionResult();
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<RefreshRefreshTokenResponse>> RefreshFromToken(
        [FromBody] RefreshRefreshTokenRequest refreshToken, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new RefreshTokenInputPort(refreshToken.RefreshToken), ct);

        return _Result.ToActionResult();
    }

    #endregion

    #region - - - Nested Types - - -

    /// <summary>The HTTP request body shape (kept separate from the use-case command).</summary>
    public sealed record LoginRequest(string UserNameOrEmail, string Password);
    public sealed record RefreshRefreshTokenRequest(string RefreshToken);

    #endregion
}
