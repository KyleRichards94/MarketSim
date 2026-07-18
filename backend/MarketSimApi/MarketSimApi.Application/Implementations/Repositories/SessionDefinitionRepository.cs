using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarketSimApi.Application.Implementations.Repositories;

public class SessionDefinitionRepository(IMarketSimDbContext dbContext) : ISessionDefinitionRepository
{
    #region - - - Fields - - -

    private readonly IMarketSimDbContext DbContext = dbContext;

    #endregion

    #region - - - Methods - - -

    public async Task<SessionDefinition?> GetAsync(Guid definitionId, CancellationToken ct)
        => await DbContext.SessionDefinitions.AsNoTracking().FirstOrDefaultAsync(definition => definition.ID == definitionId, ct);

    public async Task<IReadOnlyList<SessionDefinition>> AllAsync(CancellationToken ct)
        => await DbContext.SessionDefinitions.AsNoTracking().OrderBy(definition => definition.Name).ToListAsync(ct);

    public async Task CreateAsync(SessionDefinition definition, CancellationToken ct)
    {
        DbContext.SessionDefinitions.Add(definition);
        await DbContext.SaveChangesAsync(ct);
    }

    public async Task<SessionDefinition?> GetForUpdateAsync(Guid definitionId, CancellationToken ct)
        => await DbContext.SessionDefinitions.FirstOrDefaultAsync(definition => definition.ID == definitionId, ct);

    public async Task UpdateAsync(SessionDefinition definition, CancellationToken ct)
        => await DbContext.SaveChangesAsync(ct);

    public async Task<bool> NameExistsAsync(string name, Guid? excludingId, CancellationToken ct)
        => await DbContext.SessionDefinitions
            .AsNoTracking()
            .AnyAsync(definition => definition.Name == name && (excludingId == null || definition.ID != excludingId), ct);

    #endregion
}
