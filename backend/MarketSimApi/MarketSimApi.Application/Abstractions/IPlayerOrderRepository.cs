using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

// Read surface for the persisted order log (scoped, request-pipeline side). The hub's
// background loops never use this — they write through the singleton IPlayerOrderWriter.
public interface IPlayerOrderRepository
{
    // Every order one portfolio placed, in the order they hit the tick timeline — the
    // session's action log.
    Task<IReadOnlyList<PlayerOrder>> ForPortfolioAsync(Guid portfolioId, CancellationToken ct);
}
