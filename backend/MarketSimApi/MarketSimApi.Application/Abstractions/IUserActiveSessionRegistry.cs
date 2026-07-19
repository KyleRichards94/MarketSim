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
}
