using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace MarketSimApi.Application.Implementations;

// Singleton journal for the hub's background loops: each batch gets its own short-lived scope
// (and therefore its own DbContext), because the broadcast loop outlives any request scope.
public sealed class PortfolioSnapshotWriter(IServiceScopeFactory scopeFactory) : IPortfolioSnapshotWriter
{
    #region - - - Fields - - -

    private readonly IServiceScopeFactory ScopeFactory = scopeFactory;

    #endregion

    #region - - - Methods - - -

    public async Task WriteAsync(IReadOnlyList<PortfolioSnapshot> snapshots, CancellationToken ct)
    {
        if (snapshots.Count == 0)
            return;

        using var _Scope = this.ScopeFactory.CreateScope();
        var _DbContext = _Scope.ServiceProvider.GetRequiredService<IMarketSimDbContext>();

        _DbContext.PortfolioSnapshots.AddRange(snapshots);
        await _DbContext.SaveChangesAsync(ct);
    }

    #endregion
}
