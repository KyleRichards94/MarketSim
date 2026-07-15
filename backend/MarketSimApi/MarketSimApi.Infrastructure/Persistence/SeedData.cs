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
    public const string DayTraderSprintDigest = "94E638C82EBBE73B9F12E47F2A597A3E29153BB207378578517E6EE4B3923625";
    public const string IntradayRushDigest = "9F9AC01DC816A713FF35721EDC5E7D5EE3C65C0DE72FA41C96AC7DEB31DDF28F";
    public const string PortfolioMasterDigest = "AB4DCFEC7988F6D98B4BEBF6F7BD62A6812F8C6481E09D816C59961E825CE962";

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

        // The built-in game-types: free play plus three seeded, verifiable challenges.
        // Time model per definition: SimSpanPerTickSeconds is the HORIZON (what a tick means on
        // the sim calendar) and TickRateMs is the PACING (wall time between ticks; locked for
        // competitions). Wall time limit = TickBudget x TickRateMs; the tick rate never affects
        // the market path, so the baseline digest depends only on seed + span + budget.
        modelBuilder.Entity<SessionDefinition>().HasData(
            new SessionDefinition
            {
                ID = FreePlayDefinitionId,
                Name = "Free Play",
                Description = "An open sandbox: fresh random market every run, play with the tick rate freely, no time limit.",
                SeedPolicy = SeedPolicy.RandomPerRun,
                SimSpanPerTickSeconds = 1.0,
                TickRatePolicy = TickRatePolicy.UserControlled,
                TickRateMs = 500,
                DurationPolicy = DurationPolicy.Unbounded,
            },
            new SessionDefinition
            {
                ID = DayTraderSprintDefinitionId,
                Name = "Day Trader Sprint",
                Description = "5 minutes at a locked 250ms tick. Every player faces the identical seeded market — scalp the same tape and prove it.",
                SeedPolicy = SeedPolicy.Fixed,
                FixedSeed = DayTraderSprintSeed,
                SimSpanPerTickSeconds = 1.0,             // 1 tick = 1 sim-second (intraday feel)
                TickRatePolicy = TickRatePolicy.Locked,
                TickRateMs = 250,
                DurationPolicy = DurationPolicy.TickBudget,
                TickBudget = 1200,                       // x 250ms = 5 minutes wall
                SimStartTime = ChallengeSimStartTime,
                CatalogueHash = ExpectedCatalogueHash,
                BaselineDigest = DayTraderSprintDigest,
            },
            new SessionDefinition
            {
                ID = IntradayRushDefinitionId,
                Name = "Intraday Rush",
                Description = "15 minutes at a locked 500ms tick, one sim-minute per tick — the same seeded trading week for everyone.",
                SeedPolicy = SeedPolicy.Fixed,
                FixedSeed = IntradayRushSeed,
                SimSpanPerTickSeconds = 60.0,            // 1 tick = 1 sim-minute
                TickRatePolicy = TickRatePolicy.Locked,
                TickRateMs = 500,
                DurationPolicy = DurationPolicy.TickBudget,
                TickBudget = 1800,                       // x 500ms = 15 minutes wall
                SimStartTime = ChallengeSimStartTime,
                CatalogueHash = ExpectedCatalogueHash,
                BaselineDigest = IntradayRushDigest,
            },
            new SessionDefinition
            {
                ID = PortfolioMasterDefinitionId,
                Name = "Portfolio Master",
                Description = "5 minutes at a locked 500ms tick, one trading day per tick — about two and a half simulated years. Build the strongest portfolio.",
                SeedPolicy = SeedPolicy.Fixed,
                FixedSeed = PortfolioMasterSeed,
                SimSpanPerTickSeconds = 23400.0,         // 1 tick = 1 trading day (6.5h)
                TickRatePolicy = TickRatePolicy.Locked,
                TickRateMs = 500,
                DurationPolicy = DurationPolicy.TickBudget,
                TickBudget = 600,                        // x 500ms = 5 minutes wall
                SimStartTime = ChallengeSimStartTime,
                CatalogueHash = ExpectedCatalogueHash,
                BaselineDigest = PortfolioMasterDigest,
            });
    }

    #endregion
}
