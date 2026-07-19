using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarketSimApi.Infrastructure.Persistence.Repositories;

public sealed class ChallengeRunRepository(IMarketSimDbContext dbContext) : IChallengeRunRepository
{
    #region - - - Fields - - -

    private readonly IMarketSimDbContext DbContext = dbContext;

    #endregion

    #region - - - Methods - - -

    public Task<int> CountParticipantsAsync(Guid definitionId, string baselineDigest, CancellationToken ct)
        => this.DbContext.ChallengeRuns
            .AsNoTracking()
            .Where(run => run.DefinitionID == definitionId && run.BaselineDigest == baselineDigest)
            .Select(run => run.UserID)
            .Distinct()
            .CountAsync(ct);

    public async Task<IReadOnlyList<ChallengeRun>> GetTopByEquityAsync(
        Guid definitionId, string baselineDigest, int take, CancellationToken ct)
        => await this.DbContext.ChallengeRuns
            .AsNoTracking()
            .Where(run => run.DefinitionID == definitionId && run.BaselineDigest == baselineDigest)
            .OrderByDescending(run => run.FinalEquity)
            .Take(take)
            .ToListAsync(ct);

    #endregion
}
