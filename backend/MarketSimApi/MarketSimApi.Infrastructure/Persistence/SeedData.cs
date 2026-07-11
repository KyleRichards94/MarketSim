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

    // --- Session definitions (game-types) ---

    public static readonly Guid FreePlayDefinitionId = Guid.Parse("a0a00000-0000-0000-0000-000000000001");
    public static readonly Guid DayTraderSprintDefinitionId = Guid.Parse("a0a00000-0000-0000-0000-000000000002");
    public static readonly Guid IntradayRushDefinitionId = Guid.Parse("a0a00000-0000-0000-0000-000000000003");
    public static readonly Guid PortfolioMasterDefinitionId = Guid.Parse("a0a00000-0000-0000-0000-000000000004");

    // Published scenario seeds for the three seeded challenges. NEVER change these once a
    // leaderboard exists for the definition — a new market is a new definition.
    public const long DayTraderSprintSeed = 0x5EED_0DA7_0001_0001;
    public const long IntradayRushSeed = 0x5EED_0DA7_0002_0001;
    public const long PortfolioMasterSeed = 0x5EED_0DA7_0003_0001;

    // The fixed simulation-clock epoch every seeded challenge starts at (a Monday 09:30 UTC), so
    // sim timestamps — and therefore the baseline digest — reproduce on every run.
    public static readonly DateTime ChallengeSimStartTime = new(2026, 1, 5, 9, 30, 0, DateTimeKind.Utc);

    // Verification fingerprints, computed by the golden-master test in MarketSimApi.Tests
    // (DeterminismTests) and pinned here. The test recomputes them on every run — if the engine,
    // the PRNG, or the news catalogue drifts, the test goes red before a scenario silently breaks.
    public const long ExpectedCatalogueHash = -4253284647938233761;
    public const string DayTraderSprintDigest = "15D3B3D0279383235159DC616BFB70B60F43C2F8D8C3F9CA99C4FB038A382292";
    public const string IntradayRushDigest = "1B283C04F63B6B3EDE84EEDB75A3367C2276B1C632F068174F7CE0EB5D6216C9";
    public const string PortfolioMasterDigest = "D8CCB3A47D5C7AE96EDB106D716CF36BAC8B6EC1CD3CCF1D0882A56B3C602EDD";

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

        // The 100 hand-authored news-shock templates (see NewsSeedData).
        modelBuilder.Entity<NewsEvent>().HasData(NewsSeedData.Build());

        // The built-in game-types: free play plus three seeded, verifiable challenges. Budgets
        // are in ticks at one tick per 500ms wall — 600 ≈ 5 minutes, 1800 ≈ 15 minutes. The
        // locked speed level is the definition's "set time step" (index into the speed presets).
        modelBuilder.Entity<SessionDefinition>().HasData(
            new SessionDefinition
            {
                ID = FreePlayDefinitionId,
                Name = "Free Play",
                Description = "An open sandbox: fresh random market every run, change the time step freely, no time limit.",
                SeedPolicy = SeedPolicy.RandomPerRun,
                SpeedPolicy = SpeedPolicy.UserControlled,
                SpeedLevel = 0,
                DurationPolicy = DurationPolicy.Unbounded,
            },
            new SessionDefinition
            {
                ID = DayTraderSprintDefinitionId,
                Name = "Day Trader Sprint",
                Description = "5 minutes at real-time ticks. Every player faces the identical seeded market — scalp the same tape and prove it.",
                SeedPolicy = SeedPolicy.Fixed,
                FixedSeed = DayTraderSprintSeed,
                SpeedPolicy = SpeedPolicy.Locked,
                SpeedLevel = 0,                          // Real-time
                DurationPolicy = DurationPolicy.TickBudget,
                TickBudget = 600,                        // ≈ 5 minutes
                SimStartTime = ChallengeSimStartTime,
                CatalogueHash = ExpectedCatalogueHash,
                BaselineDigest = DayTraderSprintDigest,
            },
            new SessionDefinition
            {
                ID = IntradayRushDefinitionId,
                Name = "Intraday Rush",
                Description = "15 minutes at 1 sim-minute per tick. The same seeded trading week for everyone — ride the intraday swings.",
                SeedPolicy = SeedPolicy.Fixed,
                FixedSeed = IntradayRushSeed,
                SpeedPolicy = SpeedPolicy.Locked,
                SpeedLevel = 1,                          // 1 min / tick
                DurationPolicy = DurationPolicy.TickBudget,
                TickBudget = 1800,                       // ≈ 15 minutes
                SimStartTime = ChallengeSimStartTime,
                CatalogueHash = ExpectedCatalogueHash,
                BaselineDigest = IntradayRushDigest,
            },
            new SessionDefinition
            {
                ID = PortfolioMasterDefinitionId,
                Name = "Portfolio Master",
                Description = "5 minutes at 1 trading day per tick — about two and a half simulated years. Identical seeded market for all: build the strongest portfolio.",
                SeedPolicy = SeedPolicy.Fixed,
                FixedSeed = PortfolioMasterSeed,
                SpeedPolicy = SpeedPolicy.Locked,
                SpeedLevel = 4,                          // 1 day / tick
                DurationPolicy = DurationPolicy.TickBudget,
                TickBudget = 600,                        // ≈ 5 minutes
                SimStartTime = ChallengeSimStartTime,
                CatalogueHash = ExpectedCatalogueHash,
                BaselineDigest = PortfolioMasterDigest,
            });
    }

    #endregion
}
