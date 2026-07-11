using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarketSimApi.Application.Implementations.Repositories;

public class NewsEventRepository(IMarketSimDbContext dbContext) : INewsEventRepository
{
    #region - - - Fields - - -

    private readonly IMarketSimDbContext DbContext = dbContext;

    #endregion

    #region - - - Methods - - -

    public async Task CreateAsync(NewsEvent newsEvent, CancellationToken ct)
    {
        DbContext.NewsEvents.Add(newsEvent);
        await DbContext.SaveChangesAsync(ct);
    }

    public async Task<NewsEvent?> GetAsync(Guid id, CancellationToken ct)
        => await DbContext.NewsEvents.FirstOrDefaultAsync(n => n.ID == id, ct);

    // Ordered by ID so the catalogue arrives in a stable sequence — seeded shock selection
    // indexes into it, so row order is part of a scenario's determinism.
    public async Task<IReadOnlyList<NewsEvent>> AllAsync(CancellationToken ct)
        => await DbContext.NewsEvents.AsNoTracking().OrderBy(newsEvent => newsEvent.ID).ToListAsync(ct);

    public async Task<IReadOnlyList<NewsEvent>> BySectorAsync(string sector, CancellationToken ct)
        => await DbContext.NewsEvents.AsNoTracking().Where(n => n.Sector == sector).ToListAsync(ct);

    public async Task UpdateAsync(NewsEvent newsEvent, CancellationToken ct)
        => await DbContext.SaveChangesAsync(ct);

    public async Task DeleteAsync(NewsEvent newsEvent, CancellationToken ct)
    {
        DbContext.NewsEvents.Remove(newsEvent);
        await DbContext.SaveChangesAsync(ct);
    }

    #endregion
}
