namespace MarketSimApi.Application.Abstractions;

// Tracks which live session each authenticated user is connected to (via the session hub).
// Ref-counted so the same user can open multiple tabs on one session; cleared when the last
// connection leaves.
public interface IUserActiveSessionRegistry
{
    Guid? GetActiveSessionId(Guid userId);

    // Succeeds when the user is not in a session, or is entering the same session again.
    // Fails when they are connected to a different session.
    bool TryEnter(Guid userId, Guid sessionId, out Guid? conflictingSessionId);

    void Leave(Guid userId, Guid sessionId);

    // Force-release the user's claim on a specific session (its run was superseded/terminated).
    // Session-scoped: only clears the mapping if it still points at this session, so a late
    // Leave from an orphaned connection can never clobber a newer run the user has since started.
    void Clear(Guid userId, Guid sessionId);
}
