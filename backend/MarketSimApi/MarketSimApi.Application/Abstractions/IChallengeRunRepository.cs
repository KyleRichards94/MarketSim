using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

public interface IChallengeRunRepository
{
    // Distinct scorers on one published board key (definition + pinned digest).
    Task<int> CountParticipantsAsync(Guid definitionId, string baselineDigest, CancellationToken ct);

    // Richest-first slice for the public board. Callers distinct-by-user in memory — EF cannot
    // translate grouped-First for "best run per user".
    Task<IReadOnlyList<ChallengeRun>> GetTopByEquityAsync(
        Guid definitionId, string baselineDigest, int take, CancellationToken ct);
}
