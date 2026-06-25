using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

public interface IUserRepository
{
    Task CreateUserAsync(User user, CancellationToken ct);
    Task<bool> DoesUserExistAsync(string userName, string email, CancellationToken ct);
    Task<User?> FindByUserNameOrEmailAsync(string userNameOrEmail, CancellationToken ct);
    Task<User?> FindByIDAsync(Guid id, CancellationToken ct);
    Task<User?> FindByIDTrackedAsync(Guid id, CancellationToken ct);
    Task<IEnumerable<User>> FindByIDsAsync(IEnumerable<Guid> ids, CancellationToken ct);
    Task<IEnumerable<User>> AllUsersAsync (CancellationToken ct);
    Task<bool> DoesOtherUserExistAsync(Guid excludingId, string userName, string email, CancellationToken ct);
    Task UpdateUserAsync(User user, CancellationToken ct);
    Task DeleteUserAsync(User user, CancellationToken ct);
}
