using Microsoft.EntityFrameworkCore;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

/// <summary>
/// Injectable abstraction over the EF Core context, exposed at the Application surface.
/// Application repositories depend on this; the concrete MarketSimDbContext in
/// Infrastructure implements it. Application references EF Core *core* (DbSet) but not
/// any database provider — the provider stays in Infrastructure.
/// </summary>
public interface IMarketSimDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<TradingSession> TradingSessions { get; }
    DbSet<SessionDefinition> SessionDefinitions { get; }
    DbSet<SessionPortfolio> SessionPortfolios { get; }
    DbSet<PortfolioSnapshot> PortfolioSnapshots { get; }
    DbSet<PlayerOrder> PlayerOrders { get; }
    DbSet<NewsEvent> NewsEvents { get; }
    DbSet<ChallengeRun> ChallengeRuns { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
