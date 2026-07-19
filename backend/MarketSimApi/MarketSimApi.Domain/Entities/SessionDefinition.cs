namespace MarketSimApi.Domain.Entities;

// A game-type: the RULES a trading session runs under, composed of small policies. Session styles
// are rows of this table (portal-editable later), not subclasses — new styles are new rows.
// A TradingSession is one RUN of a definition, with the policies resolved and snapshotted on it.
public class SessionDefinition
{
    public Guid ID { get; set; }

    public required string Name { get; set; }
    public required string Description { get; set; }

    // --- Backplate (cover art) ---
    // Stable ref into the image store (a server-generated file name) for the game-type's card /
    // session backdrop art. PRESENTATION ONLY: like name/description it must never touch the
    // CatalogueHash/BaselineDigest — the fingerprint is engine-only. Null => no art (hatch card).
    public string? BackplateImageRef { get; set; }

    // --- Asset pool (per-definition universe) ---
    // The tradable instruments this game-type runs, as an ORDERED JSON array of ticker codes
    // (e.g. ["NOVA","BYTE","GRID"]). Null/empty => the full static 4x3 grid (back-compat: legacy
    // definitions and free play). Selection AND order are determinism inputs — they seed the
    // per-symbol streams — so changing them re-fingerprints the scenario (folded into the digest
    // at publish). Stored as JSON, mirroring how NewsEvent.FlowOn persists its map.
    public string? UniverseSymbolsJson { get; set; }

    // --- News policy: how news arrives ---
    // The delivery mode. Arrival shapes the market path, so mode + cadence are engine inputs and
    // fold into the baseline digest (unlike pacing knobs). Defaults to the classic tape.
    public NewsMode NewsMode { get; set; }

    // The starting cash for the run.
    public decimal StartingCash { get; set; } = 1000000;

    // OpenRandom's spawn cadence: on average one shock per ticker every N ticks. Null => the
    // classic 120; meaningless (and stored null) for None / TurnBased.
    public int? NewsSpawnIntervalTicks { get; set; }

    // TurnBased schedule (engine inputs — fold into the digest). Null when mode isn't TurnBased.
    public int? TicksPerTurn { get; set; }
    public int? StoriesPerWave { get; set; }

    // TurnBased delivery pacing (hub-only — NOT fingerprinted). Null when mode isn't TurnBased.
    public ActionWindowMode? ActionWindowMode { get; set; }
    public int? ActionWindowSeconds { get; set; }

    // --- Seed policy: what market the run faces ---
    public SeedPolicy SeedPolicy { get; set; }

    // The maximum number of trades per run.
    public int MaxTradesPerRun { get; set; } = 10000;

    // The published scenario seed when SeedPolicy is Fixed (stored signed; the sim uses it unsigned).
    public long? FixedSeed { get; set; }

    // --- Time model ---
    // The simulated calendar time one tick represents — the definition's HORIZON design choice
    // (~1s/tick for day-trading game-types, a trading day/tick for portfolio ones). Fixed for
    // every run; it labels the sim clock and paces shock calendars, never volume.
    public double SimSpanPerTickSeconds { get; set; }

    // --- Tick-rate policy: the wall-clock pacing knob ---
    public TickRatePolicy TickRatePolicy { get; set; }

    // Locked => the run's fixed pacing. UserControlled => the rate the run opens at; the user
    // may then move it within the server clamps.
    public int TickRateMs { get; set; }

    // --- Duration policy: the time limit ---
    public DurationPolicy DurationPolicy { get; set; }

    // The run's length in ticks when DurationPolicy is TickBudget. Wall time = budget x rate.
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
    // Note: the digest depends on seed + span + budget, NEVER on the tick rate.
    public string? BaselineDigest { get; set; }
}
