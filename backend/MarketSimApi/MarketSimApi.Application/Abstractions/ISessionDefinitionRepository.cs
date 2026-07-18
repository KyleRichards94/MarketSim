using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

public interface ISessionDefinitionRepository
{
    Task<SessionDefinition?> GetAsync(Guid definitionId, CancellationToken ct);

    Task<IReadOnlyList<SessionDefinition>> AllAsync(CancellationToken ct);

    Task CreateAsync(SessionDefinition definition, CancellationToken ct);

    // Tracked read for the write path (update / publish) — the returned entity may be mutated
    // then persisted via UpdateAsync. GetAsync stays no-tracking for the read/run paths.
    Task<SessionDefinition?> GetForUpdateAsync(Guid definitionId, CancellationToken ct);

    Task UpdateAsync(SessionDefinition definition, CancellationToken ct);

    // Name is uniquely indexed; a pre-check turns the collision into a clean 409 instead of a
    // DbUpdateException. Pass the edited definition's own id to excludingId so it doesn't clash
    // with itself on update.
    Task<bool> NameExistsAsync(string name, Guid? excludingId, CancellationToken ct);
}
