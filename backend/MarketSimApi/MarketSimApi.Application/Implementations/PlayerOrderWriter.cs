using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Simulation.Trading;
using MarketSimApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MarketSimApi.Application.Implementations;

// Singleton journal for the hub's background loops: each batch gets its own short-lived scope
// (and its own DbContext) because the loops outlive any request scope. Order rows UPSERT by
// id — the same order is written as Working and later overwritten by its terminal state —
// and the balance write-through pins the portfolio rows to their post-fill numbers.
public sealed class PlayerOrderWriter(IServiceScopeFactory scopeFactory) : IPlayerOrderWriter
{
    #region - - - Fields - - -

    private readonly IServiceScopeFactory ScopeFactory = scopeFactory;

    #endregion

    #region - - - Methods - - -

    public async Task WriteAsync(
        IReadOnlyList<PlayerOrder> orders,
        IReadOnlyList<PortfolioBalance> portfolioBalances,
        CancellationToken ct)
    {
        if (orders.Count == 0 && portfolioBalances.Count == 0)
            return;

        using var _Scope = this.ScopeFactory.CreateScope();
        var _DbContext = _Scope.ServiceProvider.GetRequiredService<IMarketSimDbContext>();

        if (orders.Count > 0)
        {
            // One round trip to learn which of the batch's ids already exist, then add or
            // overwrite accordingly. Batches are tiny — human-paced order flow.
            var _OrderIds = orders.Select(order => order.ID).ToList();
            var _ExistingById = await _DbContext.PlayerOrders
                .Where(order => _OrderIds.Contains(order.ID))
                .ToDictionaryAsync(order => order.ID, ct);

            foreach (var _Order in orders)
            {
                if (_ExistingById.TryGetValue(_Order.ID, out var _Existing))
                {
                    _Existing.Status = _Order.Status;
                    _Existing.FilledQuantity = _Order.FilledQuantity;
                    _Existing.AverageFillPrice = _Order.AverageFillPrice;
                    _Existing.Reason = _Order.Reason;
                    _Existing.CompletedAtTick = _Order.CompletedAtTick;
                    _Existing.CompletedSimTime = _Order.CompletedSimTime;
                    _Existing.CompletedAtUtc = _Order.CompletedAtUtc;
                }
                else
                {
                    _DbContext.PlayerOrders.Add(_Order);
                }
            }
        }

        foreach (var _Balance in portfolioBalances)
        {
            var _PortfolioRow = await _DbContext.SessionPortfolios
                .FirstOrDefaultAsync(portfolio => portfolio.ID == _Balance.PortfolioID, ct);
            if (_PortfolioRow is null)
                continue;

            _PortfolioRow.Cash = _Balance.Cash;
            _PortfolioRow.RealizedPnL = _Balance.RealizedPnL;
        }

        await _DbContext.SaveChangesAsync(ct);
    }

    #endregion
}
