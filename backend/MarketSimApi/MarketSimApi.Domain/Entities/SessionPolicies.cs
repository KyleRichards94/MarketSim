namespace MarketSimApi.Domain.Entities;

// How a run of a SessionDefinition gets its scenario seed.
public enum SeedPolicy
{
    // A fresh random seed per run (free play). The resolved seed is still recorded on the run.
    RandomPerRun = 0,

    // Every run uses the definition's FixedSeed — all players face the identical baseline market,
    // making scores comparable (seeded challenges / leaderboards).
    Fixed = 1,
}

// Who controls the tick RATE (wall-clock pacing) during a run. The tick rate never affects the
// market itself — the market path is a pure function of seed + tick index — so this is purely
// about play pacing and fairness of decision time.
public enum TickRatePolicy
{
    // The user may change the tick rate freely within the server's clamps (free play).
    UserControlled = 0,

    // The definition's TickRateMs is fixed for the run — every competitor gets the same
    // decision cadence, and the wall-clock time limit (TickBudget x rate) is identical.
    Locked = 1,
}

// How news ARRIVES in a run of this definition — the delivery mode from the News Delivery Modes
// design. Arrival shapes the market path, so the mode (and its schedule knobs) are engine inputs
// and fold into the baseline digest; the same seed under a different mode is a different scenario.
public enum NewsMode
{
    // The continuous tape (today's behaviour, formalised): a seeded per-tick trickle of shocks.
    OpenRandom = 0,

    // No news at all — the pure, number-driven deterministic tape (bot benchmarks). Thanks to
    // per-purpose RNG stream independence, switching news off leaves every other draw untouched.
    None = 1,

    // News arrives in scheduled waves at turn boundaries; the hub freezes (or slow-mos) so the
    // player can read before the next turn. Arrival is engine-side; the pause is hub pacing.
    TurnBased = 2,
}

// How a TurnBased action window ends. Hub-only pacing — never folds into the baseline digest.
public enum ActionWindowMode
{
    // Solo default: the sim freezes until the session owner acknowledges the wave.
    PlayerPaced = 0,

    // Competitive: a bounded wall-clock window, identical for every competitor.
    Timed = 1,
}

// How a run ends.
public enum DurationPolicy
{
    // Runs until the last client leaves (free play).
    Unbounded = 0,

    // Ends after the definition's TickBudget ticks — the "set time limit". Budgeted in TICKS, not
    // wall-clock, so lag or disconnects can never change the market slice a competitor faces.
    TickBudget = 1,
}
