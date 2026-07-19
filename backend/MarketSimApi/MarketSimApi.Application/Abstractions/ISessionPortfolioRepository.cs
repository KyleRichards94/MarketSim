using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

public interface ISessionPortfolioRepository
{
    // The join-time entry point enforcing 1 user x 1 session = 1 portfolio: returns the
    // existing row or creates it with the given starting cash (racing joiners resolve to the
    // same row via the unique index).
    Task<SessionPortfolio> GetOrCreateAsync(Guid sessionId, Guid userId, decimal startingCash, CancellationToken ct);

    Task<SessionPortfolio?> GetAsync(Guid sessionId, Guid userId, CancellationToken ct);

    // Every portfolio the user has held across sessions (newest first), projected to the HTTP
    // history row — no intermediate reshape in the use case.
    Task<IReadOnlyList<PortfolioHistoryBody>> HistoryAsync(Guid userId, CancellationToken ct);

    // The full tick-stamped snapshot series for one portfolio, in tick order — a replay reel.
    Task<IReadOnlyList<PortfolioSnapshot>> SnapshotsAsync(Guid portfolioId, CancellationToken ct);
}

// Wire row for the session-histories listing (also the HTTP body). Projected once in HistoryAsync.
public sealed record PortfolioHistoryBody(
    Guid PortfolioID,
    Guid SessionID,
    DateTime SessionStartedAt,
    string? DefinitionName,
    decimal StartingCash,
    decimal Cash,
    decimal RealizedPnL,
    decimal? LastEquity,
    long? LastTickIndex,
    DateTime CreatedAt);
