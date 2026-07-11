namespace MarketSimApi.Domain.Entities;

// A game-type: the RULES a trading session runs under, composed of small policies. Session styles
// are rows of this table (portal-editable later), not subclasses — new styles are new rows.
// A TradingSession is one RUN of a definition, with the policies resolved and snapshotted on it.
public class SessionDefinition
{
    public Guid ID { get; set; }

    public required string Name { get; set; }
    public required string Description { get; set; }

    // --- Seed policy: what market the run faces ---
    public SeedPolicy SeedPolicy { get; set; }

    // The published scenario seed when SeedPolicy is Fixed (stored signed; the sim uses it unsigned).
    public long? FixedSeed { get; set; }

    // --- Speed policy: the time-step ---
    public SpeedPolicy SpeedPolicy { get; set; }

    // Locked => the run's fixed time-step. UserControlled => the level the run opens at.
    public int SpeedLevel { get; set; }

    // --- Duration policy: the time limit ---
    public DurationPolicy DurationPolicy { get; set; }

    // The run's length in ticks when DurationPolicy is TickBudget (e.g. 5 min ≈ 600 ticks at 2/s).
    public int? TickBudget { get; set; }

    // The fixed simulation-clock epoch seeded runs start at, so timestamps are reproducible.
    // Null => the run starts at wall-clock now (free play).
    public DateTime? SimStartTime { get; set; }

    // --- Verification fingerprints (Fixed-seed definitions only) ---

    // Hash of the shock catalogue this definition was authored against; a portal edit to the
    // catalogue changes the live hash and exposes the drift.
    public long? CatalogueHash { get; set; }

    // The expected tick-stream digest of the untouched baseline run (opening snapshot + TickBudget
    // steps). Two seeded runs must reproduce this exactly — the leaderboard fairness proof.
    public string? BaselineDigest { get; set; }
}
