using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Simulation;

// The ARRIVAL half of a definition's news policy, resolved for the engine: which delivery mode
// runs and how often the continuous tape spawns. This is the layer that shapes the market path —
// it is seeded and folds into the baseline digest. Delivery PACING (pauses, slow-mo, wave
// ceremony) is the hub's wall-clock concern and never appears here, exactly like the tick rate.
public sealed record NewsArrivalPolicy(NewsMode Mode, double SpawnIntervalTicks)
{
    #region - - - Fields - - -

    // The classic cadence: ~1 shock per ticker per 120 ticks.
    public const double DefaultSpawnIntervalTicks = 120.0;

    // Today's behaviour: the continuous tape at the classic cadence. Runs that carry no explicit
    // policy (legacy definitions, free play) resolve to this, so every pinned digest predating
    // the policy reproduces unchanged.
    public static readonly NewsArrivalPolicy Default = new(NewsMode.OpenRandom, DefaultSpawnIntervalTicks);

    #endregion

    #region - - - Methods - - -

    // The one place a definition/run's stored knobs (mode + nullable interval) become the
    // engine's resolved policy — a null interval means the classic cadence.
    public static NewsArrivalPolicy Resolve(NewsMode mode, int? spawnIntervalTicks)
        => new(mode, spawnIntervalTicks ?? DefaultSpawnIntervalTicks);

    #endregion
}
