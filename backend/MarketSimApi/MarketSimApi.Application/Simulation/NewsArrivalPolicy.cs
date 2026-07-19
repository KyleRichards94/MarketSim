using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Simulation;

// The ARRIVAL half of a definition's news policy, resolved for the engine: which delivery mode
// runs and the schedule knobs that shape when shocks spawn. This is the layer that shapes the
// market path — it is seeded and folds into the baseline digest. Delivery PACING (pauses,
// slow-mo, wave ceremony) is the hub's wall-clock concern and never appears here, exactly like
// the tick rate.
public sealed record NewsArrivalPolicy(
    NewsMode Mode,
    double SpawnIntervalTicks,
    int TicksPerTurn = 0,
    int StoriesPerWave = 0)
{
    #region - - - Fields - - -

    // The classic OpenRandom cadence: ~1 shock per ticker per 120 ticks.
    public const double DefaultSpawnIntervalTicks = 120.0;

    // Sensible TurnBased defaults when an author leaves the schedule knobs blank.
    public const int DefaultTicksPerTurn = 60;
    public const int DefaultStoriesPerWave = 3;

    // Today's behaviour: the continuous tape at the classic cadence. Runs that carry no explicit
    // policy (legacy definitions, free play) resolve to this, so every pinned digest predating
    // the policy reproduces unchanged.
    public static readonly NewsArrivalPolicy Default = new(NewsMode.OpenRandom, DefaultSpawnIntervalTicks);

    #endregion

    #region - - - Methods - - -

    // The one place a definition/run's stored knobs become the engine's resolved policy.
    public static NewsArrivalPolicy Resolve(
        NewsMode mode,
        int? spawnIntervalTicks,
        int? ticksPerTurn = null,
        int? storiesPerWave = null)
        => mode switch
        {
            NewsMode.None => new(NewsMode.None, 0),
            NewsMode.TurnBased => new(
                NewsMode.TurnBased,
                SpawnIntervalTicks: 0,
                TicksPerTurn: ticksPerTurn ?? DefaultTicksPerTurn,
                StoriesPerWave: storiesPerWave ?? DefaultStoriesPerWave),
            _ => new(NewsMode.OpenRandom, spawnIntervalTicks ?? DefaultSpawnIntervalTicks),
        };

    #endregion
}
