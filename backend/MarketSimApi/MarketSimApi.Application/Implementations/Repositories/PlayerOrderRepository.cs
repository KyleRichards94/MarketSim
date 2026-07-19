using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarketSimApi.Application.Implementations.Repositories;

public sealed class PlayerOrderRepository(IMarketSimDbContext dbContext) : IPlayerOrderRepository
{
    #region - - - Fields - - -

    private readonly IMarketSimDbContext DbContext = dbContext;

    #endregion

    #region - - - Methods - - -

    public async Task<IReadOnlyList<PlayerOrder>> ForPortfolioAsync(Guid portfolioId, CancellationToken ct)
        => await this.DbContext.PlayerOrders
            .AsNoTracking()
            .Where(order => order.PortfolioID == portfolioId)
            .OrderBy(order => order.PlacedAtTick)
            .ThenBy(order => order.PlacedAtUtc)
            .ToListAsync(ct);

    public Task<int> CountCompletedTradesAsync(Guid portfolioId, CancellationToken ct)
        => this.DbContext.PlayerOrders
            .AsNoTracking()
            .CountAsync(
                order => order.PortfolioID == portfolioId
                    && order.Side == PlayerOrderSide.Buy
                    && (order.Status == PlayerOrderStatus.Filled || order.Status == PlayerOrderStatus.PartiallyFilled),
                ct);

    #endregion
}
