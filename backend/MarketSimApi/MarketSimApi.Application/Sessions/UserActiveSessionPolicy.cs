using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;

namespace MarketSimApi.Application.Sessions;

internal static class UserActiveSessionPolicy
{
    internal static readonly Error AlreadyActive = Error.Conflict(
        "session.already_active",
        "You are already connected to another session. Close it before starting or joining a different one.");

    internal static Error? BlockIfInAnotherSession(
        IUserActiveSessionRegistry registry,
        Guid userId,
        Guid? permittedSessionId)
    {
        var _ActiveSessionId = registry.GetActiveSessionId(userId);
        if (_ActiveSessionId is null)
            return null;

        if (permittedSessionId is not null && _ActiveSessionId == permittedSessionId.Value)
            return null;

        return AlreadyActive;
    }
}
