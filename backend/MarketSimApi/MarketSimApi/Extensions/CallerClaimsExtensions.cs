using System.Security.Claims;
using MarketSimApi.Application.Auth;
using MarketSimApi.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Extensions;

public static class CallerClaimsExtensions
{
    public static Guid? TryGetCallerUserId(this ClaimsPrincipal? principal)
    {
        var _Raw = principal?.FindFirstValue(JwtClaimTypes.Uid);
        return Guid.TryParse(_Raw, out var _UserId) ? _UserId : null;
    }

    public static ActionResult<T>? UnauthorizedWithoutUid<T>(this ControllerBase controller, out Guid userId)
    {
        userId = default;
        if (controller.User.TryGetCallerUserId() is not { } _UserId)
            return Result<T>.Failure(CallerIdentity.UidClaimMissing).ToActionResult();

        userId = _UserId;
        return null;
    }

    public static ActionResult? UnauthorizedWithoutUid(this ControllerBase controller, out Guid userId)
    {
        userId = default;
        if (controller.User.TryGetCallerUserId() is not { } _UserId)
            return Result.Failure(CallerIdentity.UidClaimMissing).ToActionResult();

        userId = _UserId;
        return null;
    }
}
