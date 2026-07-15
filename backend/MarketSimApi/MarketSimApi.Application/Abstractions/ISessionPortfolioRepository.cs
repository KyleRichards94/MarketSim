using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

public interface ISessionPortfolioRepository
{
    // The join-time entry point enforcing 1 user x 1 session = 1 portfolio: returns the
    // existing row or creates it with the given starting cash (racing joiners resolve to the
    // same row via the unique index).
    Task<SessionPortfolio> GetOrCreateAsync(Guid sessionId, Guid userId, decimal startingCash, CancellationToken ct);

    Task<SessionPortfolio?> GetAsync(Guid sessionId, Guid userId, CancellationToken ct);

    // Every portfolio the user has held across sessions (newest first), enriched with the run's
    // metadata and the last journaled equity — the "session histories" listing.
    Task<IReadOnlyList<PortfolioHistoryEntry>> HistoryAsync(Guid userId, CancellationToken ct);

    // The full tick-stamped snapshot series for one portfolio, in tick order — a replay reel.
    Task<IReadOnlyList<PortfolioSnapshot>> SnapshotsAsync(Guid portfolioId, CancellationToken ct);
}

// One row of a user's portfolio history: the portfolio, the run it lived in, the game-type's
// name when the run was started from one, and the equity at the last journaled snapshot.
public sealed record PortfolioHistoryEntry(
    SessionPortfolio Portfolio,
    DateTime SessionStartedAt,
    string? DefinitionName,
    decimal? LastEquity,
    long? LastTickIndex);
