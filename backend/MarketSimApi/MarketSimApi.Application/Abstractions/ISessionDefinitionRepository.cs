using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

public interface ISessionDefinitionRepository
{
    Task<SessionDefinition?> GetAsync(Guid definitionId, CancellationToken ct);

    Task<IReadOnlyList<SessionDefinition>> AllAsync(CancellationToken ct);
}
