using System.Security.Claims;
using MarketSimApi.Application.Auth;

namespace MarketSimApi.Extensions;

public static class CallerClaimsExtensions
{
    public static Guid? TryGetCallerUserId(this ClaimsPrincipal? principal)
    {
        var _Raw = principal?.FindFirstValue(JwtClaimTypes.Uid);
        return Guid.TryParse(_Raw, out var _UserId) ? _UserId : null;
    }
}
