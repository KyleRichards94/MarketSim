using MarketSimApi.Application.Simulation.Portfolios;

namespace MarketSimApi.Application.Abstractions;

// Ends a run for good: persists the terminal marker and, for a published game-type, turns
// each account's final valuation into a ChallengeRun. Called by the session host's broadcast
// loop when the tick budget is spent; idempotent per session.
public interface ISessionFinalizer
{
    Task FinalizeAsync(
        Guid sessionId,
        long finalTickIndex,
        IReadOnlyList<(Guid UserId, PortfolioView Final)> finalViews,
        CancellationToken ct);
}
