using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

// The session hub's journaling port. The hub's broadcast loop is a long-lived background task
// with no request scope, so this is registered as a SINGLETON that opens its own unit of work
// per batch — unlike the scoped repositories the interactors use.
public interface IPortfolioSnapshotWriter
{
    Task WriteAsync(IReadOnlyList<PortfolioSnapshot> snapshots, CancellationToken ct);
}
