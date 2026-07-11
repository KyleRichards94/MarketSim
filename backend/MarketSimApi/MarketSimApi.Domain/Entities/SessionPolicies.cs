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

// Who controls the time-step (speed dial) during a run.
public enum SpeedPolicy
{
    // The user may move the dial freely (free play).
    UserControlled = 0,

    // The definition's SpeedLevel is the run's "set time step" — SetSpeed is rejected, so every
    // competitor experiences the same decision cadence.
    Locked = 1,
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
