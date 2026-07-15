using MarketSimApi.Application.Simulation.Trading;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

// Singleton journal for the hub's background loops (same shape as IPortfolioSnapshotWriter):
// order rows are UPSERTED — one row per order for its whole lifecycle, updated as the status
// advances — and the balance write-through keeps each SessionPortfolio row's cash/realized
// P&L in step with the fills that moved the live state (only fills ever touch those columns;
// market moves never do).
public interface IPlayerOrderWriter
{
    Task WriteAsync(
        IReadOnlyList<PlayerOrder> orders,
        IReadOnlyList<PortfolioBalance> portfolioBalances,
        CancellationToken ct);
}
