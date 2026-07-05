using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarketSimApi.Application.Implementations.Repositories;

public class SessionRepository(IMarketSimDbContext dbContext) : ISessionRepository
{
    #region - - - Fields - - -

    private readonly IMarketSimDbContext DbContext = dbContext;

    #endregion

    #region - - - Methods - - -

    public async Task CreateAsync(TradingSession session, CancellationToken ct)
    {
        DbContext.TradingSessions.Add(session);
        await DbContext.SaveChangesAsync(ct);
    }

    public async Task<TradingSession?> GetAsync(Guid sessionID, CancellationToken ct)
         => await DbContext.TradingSessions.FirstOrDefaultAsync(ts => ts.ID == sessionID, ct);

    #endregion
}
