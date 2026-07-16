namespace MarketSimApi.Application.Simulation;

// The free-play time-compression recipe: the game presents time PLAYFULLY, not accurately —
// a five-minute session should feel like five years of portfolio life sliding past.
//
// Two knobs define the pace; everything else derives:
//  - SimSpanPerTickSeconds: what one tick MEANS on the game calendar.
//  - GameYearsPerRealMinute: how fast that calendar should run at the default tick rate.
//
// Why a tick is a day and not the hour we first floated: the hub clamps the tick rate to
// >= 25ms of wall time per tick, so an hour-long tick can only reach 3600s/0.025s = 144,000x
// compression — about 1.4 game-years in a 5-minute session. Hitting a year per real minute
// (525,600x) needs each tick to carry at least ~3.7 game-hours; a full day per tick lands the
// default rate at a comfortable 164ms (~6 ticks/sec), well inside the 25–2000ms clamp.
//
// These defaults apply to AD-HOC free play only. Seeded challenge definitions carry their own
// span/rate in the database, and the span is an engine input — so touching these constants can
// never move a challenge's baseline digest.
public static class GamePace
{
    #region - - - Constants - - -

    // THE workshop knob: one tick = one game day.
    public const double SimSpanPerTickSeconds = 86_400.0;

    // The feel target: one real minute of play covers one game year, so 5 minutes ≈ 5 years.
    public const double GameYearsPerRealMinute = 1.0;

    // The game calendar is a flat 365-day year — leap days aren't part of the fantasy.
    public const double GameDaysPerYear = 365.0;

    #endregion

    #region - - - Fields - - -

    // Derived pacing: the wall milliseconds between ticks that makes the target hold.
    // (86,400s per tick ÷ 525,600 game-seconds per real-second → 164ms.)
    public static readonly int DefaultTickRateMs = (int)Math.Round(
        SimSpanPerTickSeconds / (GameYearsPerRealMinute * GameDaysPerYear * 86_400.0 / 60.0) * 1000.0);

    #endregion
}
