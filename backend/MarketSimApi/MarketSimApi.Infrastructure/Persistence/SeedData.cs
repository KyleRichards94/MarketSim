using Microsoft.EntityFrameworkCore;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Infrastructure.Persistence;

/// <summary>
/// Deterministic seed data applied via EF Core migrations (HasData).
/// All IDs and timestamps are constants so migrations don't drift.
/// </summary>
public static class SeedData
{
    #region - - - Fields - - -

    // Static GUIDs — never regenerate these; migrations key off them.
    public static readonly Guid AdminRoleId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid UserRoleId  = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid AdminUserId = Guid.Parse("99999999-9999-9999-9999-999999999999");

    // Fixed timestamp for deterministic seeding (must not be DateTime.UtcNow).
    private static readonly DateTime SeedTime =
        new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    // Precomputed BCrypt hash of the dev admin password "Admin123!" (workFactor 11).
    // Change the admin password after first login. SSO accounts will have a null hash.
    private const string AdminPasswordHash =
        "$2a$11$ncA6paTePWt1wUMBFtD0Fepi59zByHs0u8/LqD7v4IXe2ibkpViAe";

    #endregion

    #region - - - Methods - - -

    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>().HasData(
            new Role { ID = AdminRoleId, Name = "Admin", Description = "Full administrative access." },
            new Role { ID = UserRoleId,  Name = "User",  Description = "Standard authenticated user." });

        modelBuilder.Entity<User>().HasData(
            new User
            {
                ID = AdminUserId,
                UserName = "admin",
                Email = "admin@marketsim.local",
                PasswordHash = AdminPasswordHash,
                Created = SeedTime,
                LastUpdated = SeedTime
            });
    }

    #endregion
}
