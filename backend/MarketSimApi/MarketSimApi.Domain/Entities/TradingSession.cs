namespace MarketSimApi.Domain.Entities;

// One RUN of a SessionDefinition. The definition's policies are resolved at start and snapshotted
// here (seed drawn, speed level fixed, budget copied), so the run replays the same even if the
// definition is edited later. Pre-definition rows (all-null extras) behave as free play.
public class TradingSession
{
    #region - - - Properties - - -

    public Guid ID { get; set; }
    public DateTime StartedAt { get; set; }

    // The game-type this run was started from; null for legacy/ad-hoc free play.
    public Guid? DefinitionID { get; set; }

    // The resolved scenario seed (fixed from the definition, or drawn once for free play).
    public long? Seed { get; set; }

    // Snapshot of the resolved speed policy: the level the run opens at, and whether SetSpeed
    // is rejected for its lifetime.
    public int SpeedLevel { get; set; }
    public bool SpeedLocked { get; set; }

    // Snapshot of the duration policy: total ticks before the run auto-ends; null = unbounded.
    public int? TickBudget { get; set; }

    // The simulation-clock epoch this run's market starts at.
    public DateTime SimStartTime { get; set; }

    #endregion
}
