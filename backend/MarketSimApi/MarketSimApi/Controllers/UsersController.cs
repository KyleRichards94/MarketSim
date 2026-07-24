using MarketSimApi.Application.Features.Users.ChangePassword;
using MarketSimApi.Application.Features.Users.Create;
using MarketSimApi.Application.Features.Users.Delete;
using MarketSimApi.Application.Features.Users.Get;
using MarketSimApi.Application.Features.Users.Update;
using MarketSimApi.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Controllers;

// TODO(USR-AUTH): apply the "self-or-Admin" authorization policy (Admin-only for create/list/
// delete; self-or-Admin for get/update/password). The JWT now emits per-role ClaimTypes.Role
// claims, so the role checks this needs are ready — only the policy itself remains.
[ApiController]
[Route("api/[controller]")]
public class UsersController(ISender sender) : ControllerBase
{
    #region - - - Fields - - -

    private readonly ISender Sender = sender;

    #endregion

    #region - - - Methods - - -

    [HttpPost]
    public async Task<ActionResult> Create([FromBody] CreateUsersRequest request, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new CreateUserInputPort(request.UserName, request.Email, request.Password), ct);

        return _Result.ToActionResult();
    }

    [HttpGet("{id:guid?}")]
    public async Task<ActionResult<GetUsersResponse>> Get(Guid? id, [FromQuery] List<Guid>? request, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new GetUsersInputPort(id, request), ct);

        return _Result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new UpdateUserInputPort(
            id, request.UserName, request.Email, request.FirstName, request.LastName, request.Bio), ct);

        return _Result.ToActionResult();
    }


    [Authorize]
    [HttpPut("change-password")]
    public async Task<ActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        if (this.UnauthorizedWithoutUid(out var _UserId) is { } _Unauthorized)
            return _Unauthorized;

        var _Result = await this.Sender.Send(new ChangePasswordInputPort(_UserId, request.CurrentPassword, request.NewPassword), ct);

        return _Result.ToActionResult();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new DeleteUserInputPort(id), ct);

        return _Result.ToActionResult();
    }

    #endregion

    #region - - - Nested Types - - -

    /// <summary>HTTP body for an update (the id comes from the route).</summary>
    public sealed record UpdateUserRequest(
        string UserName,
        string Email,
        string? FirstName,
        string? LastName,
        string? Bio);
    public sealed record CreateUsersRequest(string UserName, string Email, string Password);
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    #endregion
}
