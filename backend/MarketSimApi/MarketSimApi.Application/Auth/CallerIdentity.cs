using MarketSimApi.Application.Common;

namespace MarketSimApi.Application.Auth;

public static class CallerIdentity
{
    public static readonly Error UidClaimMissing = Error.Unauthorized(
        "auth.uid_missing",
        "Sign in again to refresh your session token.");
}
