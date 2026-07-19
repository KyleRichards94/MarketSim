using MarketSimApi.Application.Abstractions;

namespace MarketSimApi.Application.Sessions;

internal static class AuthenticatedUserResolver
{
    internal static async Task<Guid?> ResolveUserIdAsync(
        IUserRepository users,
        string? userName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(userName))
            return null;

        var _User = await users.FindByUserNameOrEmailAsync(userName, cancellationToken);
        return _User?.ID;
    }
}
