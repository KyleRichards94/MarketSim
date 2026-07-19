using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

// Read surface for the persisted order log (scoped, request-pipeline side). The hub's
// background loops never use this — they write through the singleton IPlayerOrderWriter.
public interface IPlayerOrderRepository
{
    // Every order one portfolio placed, in the order they hit the tick timeline — the
    // session's action log.
    Task<IReadOnlyList<PlayerOrder>> ForPortfolioAsync(Guid portfolioId, CancellationToken ct);

    // Completed trades so far — terminal Filled/PartiallyFilled BUY rows only (the AGB-16
    // count rule; sells are exits and never count, nor do cancelled/rejected/working orders).
    // Seeds the in-memory trade-cap counter.
    Task<int> CountCompletedTradesAsync(Guid portfolioId, CancellationToken ct);
}
