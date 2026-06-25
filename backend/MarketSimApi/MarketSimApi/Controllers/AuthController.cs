using MarketSimApi.Application.Features.Auth.Login;
using MarketSimApi.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ISender _sender;

    public AuthController(ISender sender) => _sender = sender;
   
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await _sender.Send(
            new LoginInputPort(request.UserNameOrEmail, request.Password), ct);

        return result.ToActionResult();
    }

    /// <summary>The HTTP request body shape (kept separate from the use-case command).</summary>
    public sealed record LoginRequest(string UserNameOrEmail, string Password);
}
