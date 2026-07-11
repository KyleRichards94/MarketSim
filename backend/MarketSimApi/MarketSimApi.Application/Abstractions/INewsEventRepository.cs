using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

public interface INewsEventRepository
{
    Task CreateAsync(NewsEvent newsEvent, CancellationToken ct);

    // Tracked — the returned entity may be mutated then persisted via UpdateAsync/DeleteAsync.
    Task<NewsEvent?> GetAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<NewsEvent>> AllAsync(CancellationToken ct);

    // Used by the simulation to load a ticker's applicable shock catalogue at session start.
    Task<IReadOnlyList<NewsEvent>> BySectorAsync(string sector, CancellationToken ct);

    Task UpdateAsync(NewsEvent newsEvent, CancellationToken ct);

    Task DeleteAsync(NewsEvent newsEvent, CancellationToken ct);
}
