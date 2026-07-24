namespace MarketSimApi.Application.Abstractions;

// Ends a user's current live run outright, wherever it is running. Implemented by the session
// host (which owns the process-wide running markets): it stops the market — writing the terminal
// marker and each account's final score — and releases the user's active-session claim.
//
// Single-player model: one ephemeral run per user, so starting a new run supersedes the old one.
// [STUB: multiplayer] Trading lobbies will replace supersede-on-start with real join/leave, where
// one player starting elsewhere must NOT tear down a session others are still in.
public interface ISessionTerminator
{
    // Terminate the user's active run if they have one; a no-op when they don't.
    Task TerminateUserSessionAsync(Guid userId, CancellationToken ct);
}
