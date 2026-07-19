namespace MarketSimApi.Domain.Entities;

// One RUN of a SessionDefinition. The definition's policies are resolved at start and snapshotted
// here (seed drawn, tick rate and span fixed, budget copied), so the run replays the same even if
// the definition is edited later. Pre-definition rows (all-null/zero extras) behave as free play.
public class TradingSession
{
    #region - - - Properties - - -

    public Guid ID { get; set; }
    public DateTime StartedAt { get; set; }

    // The game-type this run was started from; null for legacy/ad-hoc free play.
    public Guid? DefinitionID { get; set; }

    // The resolved scenario seed (fixed from the definition, or drawn once for free play).
    public long? Seed { get; set; }
    public decimal StartingCash { get; set; } = 1000000m;

    // Snapshot of the time model: simulated seconds one tick represents (the horizon), the
    // wall-clock pacing the run opens at, and whether the user may change that pacing.
    public double SimSpanPerTickSeconds { get; set; }
    public int TickRateMs { get; set; }
    public bool TickRateLocked { get; set; }
    public int MaxTradesPerRun { get; set; } = 10000;

    // Snapshot of the duration policy: total ticks before the run auto-ends; null = unbounded.
    public int? TickBudget { get; set; }

    // Terminal state: set once when the budget is spent. An ended session refuses joins.
    public DateTime? EndedAt { get; set; }
    public long? FinalTickIndex { get; set; }

    // The simulation-clock epoch this run's market starts at.
    public DateTime SimStartTime { get; set; }

    // Snapshot of the definition's asset pool (ordered JSON array of ticker codes) so the run's
    // universe is fixed even if the definition is edited later. Null/empty => the full static grid.
    public string? UniverseSymbolsJson { get; set; }

    // Snapshot of the definition's news policy (mode + OpenRandom cadence; null interval => the
    // classic 120). Pre-policy rows default to OpenRandom — the behaviour they always had.
    public NewsMode NewsMode { get; set; }
    public int? NewsSpawnIntervalTicks { get; set; }

    // TurnBased schedule + pacing snapshot (null when the run isn't TurnBased).
    public int? TicksPerTurn { get; set; }
    public int? StoriesPerWave { get; set; }
    public ActionWindowMode? ActionWindowMode { get; set; }
    public int? ActionWindowSeconds { get; set; }

    #endregion
}
