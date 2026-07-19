using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarketSimApi.Infrastructure.Persistence.Repositories;

public class SessionPortfolioRepository(IMarketSimDbContext dbContext) : ISessionPortfolioRepository
{
    #region - - - Fields - - -

    private readonly IMarketSimDbContext DbContext = dbContext;

    #endregion

    #region - - - Methods - - -

    public async Task<SessionPortfolio> GetOrCreateAsync(Guid sessionId, Guid userId, decimal startingCash, CancellationToken ct)
    {
        var _Existing = await this.GetAsync(sessionId, userId, ct);
        if (_Existing is not null)
            return _Existing;

        var _Portfolio = new SessionPortfolio
        {
            ID = Guid.NewGuid(),
            SessionID = sessionId,
            UserID = userId,
            StartingCash = startingCash,
            Cash = startingCash,
            RealizedPnL = 0m,
            CreatedAt = DateTime.UtcNow,
        };

        this.DbContext.SessionPortfolios.Add(_Portfolio);
        try
        {
            await this.DbContext.SaveChangesAsync(ct);
            return _Portfolio;
        }
        catch (DbUpdateException)
        {
            // Two connections joined at once and the other won the unique (SessionID, UserID)
            // index — theirs IS this user's portfolio, so detach the loser and read theirs back.
            this.DbContext.SessionPortfolios.Remove(_Portfolio);
            var _WinningRow = await this.GetAsync(sessionId, userId, ct);
            if (_WinningRow is null)
                throw;

            return _WinningRow;
        }
    }

    public async Task<SessionPortfolio?> GetAsync(Guid sessionId, Guid userId, CancellationToken ct)
        => await this.DbContext.SessionPortfolios
            .FirstOrDefaultAsync(p => p.SessionID == sessionId && p.UserID == userId, ct);

    public async Task<IReadOnlyList<PortfolioHistoryBody>> HistoryAsync(Guid userId, CancellationToken ct)
        => await this.DbContext.SessionPortfolios
            .Where(portfolio => portfolio.UserID == userId)
            .OrderByDescending(portfolio => portfolio.CreatedAt)
            .Join(
                this.DbContext.TradingSessions,
                portfolio => portfolio.SessionID,
                session => session.ID,
                (portfolio, session) => new { portfolio, session })
            .Select(row => new PortfolioHistoryBody(
                row.portfolio.ID,
                row.portfolio.SessionID,
                row.session.StartedAt,
                this.DbContext.SessionDefinitions
                    .Where(definition => definition.ID == row.session.DefinitionID)
                    .Select(definition => definition.Name)
                    .FirstOrDefault(),
                row.portfolio.StartingCash,
                row.portfolio.Cash,
                row.portfolio.RealizedPnL,
                this.DbContext.PortfolioSnapshots
                    .Where(snapshot => snapshot.PortfolioID == row.portfolio.ID)
                    .OrderByDescending(snapshot => snapshot.TickIndex)
                    .Select(snapshot => (decimal?)snapshot.Equity)
                    .FirstOrDefault(),
                this.DbContext.PortfolioSnapshots
                    .Where(snapshot => snapshot.PortfolioID == row.portfolio.ID)
                    .OrderByDescending(snapshot => snapshot.TickIndex)
                    .Select(snapshot => (long?)snapshot.TickIndex)
                    .FirstOrDefault(),
                row.portfolio.CreatedAt))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PortfolioSnapshot>> SnapshotsAsync(Guid portfolioId, CancellationToken ct)
        => await this.DbContext.PortfolioSnapshots
            .Where(snapshot => snapshot.PortfolioID == portfolioId)
            .OrderBy(snapshot => snapshot.TickIndex)
            .ToListAsync(ct);

    #endregion
}
