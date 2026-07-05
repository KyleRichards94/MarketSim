using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarketSimApi.Application.Implementations.Repositories;

public class UserRepository(IMarketSimDbContext dbContext) : IUserRepository
{
    #region - - - Fields - - -

    private readonly IMarketSimDbContext DbContext = dbContext;

    #endregion

    #region - - - Methods - - -

    public async Task<IEnumerable<User>> AllUsersAsync(CancellationToken ct)
        => await DbContext.Users
                .Include(u => u.Roles)
                .AsNoTracking()
                .ToListAsync(ct);

    public async Task CreateUserAsync(User user, CancellationToken ct)
    {
        DbContext.Users.Add(user);
        await DbContext.SaveChangesAsync();
    }

    public Task<bool> DoesUserExistAsync(string userName, string email, CancellationToken ct)
        => DbContext.Users.Where(u => u.UserName == userName || u.Email == email).AnyAsync(ct);

    public Task<User?> FindByIDAsync(Guid id, CancellationToken ct)
        => DbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.ID == id, ct);

    // Tracked (no AsNoTracking) — required for update/delete so the change-tracker persists edits.
    public Task<User?> FindByIDTrackedAsync(Guid id, CancellationToken ct)
        => DbContext.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.ID == id, ct);

    public Task<bool> DoesOtherUserExistAsync(Guid excludingId, string userName, string email, CancellationToken ct)
        => DbContext.Users
            .AnyAsync(u => u.ID != excludingId && (u.UserName == userName || u.Email == email), ct);

    public async Task UpdateUserAsync(User user, CancellationToken ct)
    {
        DbContext.Users.Update(user);
        await DbContext.SaveChangesAsync(ct);
    }

    public async Task DeleteUserAsync(User user, CancellationToken ct)
    {
        DbContext.Users.Remove(user);
        await DbContext.SaveChangesAsync(ct);
    }

    public async Task<IEnumerable<User>> FindByIDsAsync(IEnumerable<Guid> ids, CancellationToken ct)
       => await DbContext.Users
            .Include(u => u.Roles)
            .AsNoTracking()
            .Where(u => ids.Contains(u.ID))
            .ToListAsync(ct);

    public Task<User?> FindByUserNameOrEmailAsync(string userNameOrEmail, CancellationToken ct)
    {
        return DbContext.Users
            .Include(u => u.Roles)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserName == userNameOrEmail || u.Email == userNameOrEmail, ct);
    }

    #endregion
}
