using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Simulation;

// The ARRIVAL half of a definition's news policy, resolved for the engine: which delivery mode
// runs and how often the continuous tape spawns. This is the layer that shapes the market path —
// it is seeded and folds into the baseline digest. Delivery PACING (pauses, slow-mo, wave
// ceremony) is the hub's wall-clock concern and never appears here, exactly like the tick rate.
public sealed record NewsArrivalPolicy(NewsMode Mode, double SpawnIntervalTicks)
{
    #region - - - Fields - - -

    // Today's behaviour: the continuous tape at ~1 shock per ticker per 120 ticks. Runs that
    // carry no explicit policy (legacy definitions, free play) resolve to this, so every pinned
    // digest predating the policy reproduces unchanged.
    public static readonly NewsArrivalPolicy Default = new(NewsMode.OpenRandom, 120.0);

    #endregion
}
