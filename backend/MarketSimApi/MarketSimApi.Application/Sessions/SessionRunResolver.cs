using System.Security.Cryptography;
using MarketSimApi.Application.Simulation;
using MarketSimApi.Application.Simulation.Portfolios;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Sessions;

// Resolves a SessionDefinition's policies into a TradingSession row at start time. Resolution
// happens once here; JoinSession and the hub load the snapshot via SessionRun.From(row).
public static class SessionRunResolver
{
    #region - - - Constants - - -

    private const int DefaultMaxTradesPerRun = 10_000;

    #endregion

    #region - - - Methods - - -

    public static TradingSession Snapshot(SessionDefinition? definition, DateTime startedAt)
    {
        return new TradingSession
        {
            ID = Guid.NewGuid(),
            StartedAt = startedAt,
            DefinitionID = definition?.ID,

            // Fixed seed => every run of this definition faces the identical baseline market.
            // RandomPerRun (or no definition) => draw once now; recording it keeps even free
            // play reproducible after the fact.
            Seed = definition is { SeedPolicy: SeedPolicy.Fixed, FixedSeed: not null }
                ? definition.FixedSeed.Value
                : DrawRandomSeed(),

            // The time model: the horizon (sim span per tick) is the definition's design choice;
            // the pacing (tick rate) is either locked or just the opening value the user may move.
            // Ad-hoc free play takes the GamePace recipe (a day per tick, a year per real minute).
            SimSpanPerTickSeconds = definition?.SimSpanPerTickSeconds is > 0 ? definition.SimSpanPerTickSeconds : GamePace.SimSpanPerTickSeconds,
            TickRateMs = definition?.TickRateMs is > 0 ? definition.TickRateMs : GamePace.DefaultTickRateMs,
            TickRateLocked = definition?.TickRatePolicy == TickRatePolicy.Locked,
            TickBudget = definition?.DurationPolicy == DurationPolicy.TickBudget ? definition.TickBudget : null,

            StartingCash = ResolveStartingCash(definition),
            MaxTradesPerRun = ResolveMaxTrades(definition),

            // Seeded runs start the sim clock at the definition's fixed epoch so timestamps (and
            // therefore the tick digest) reproduce; free play just starts "now".
            SimStartTime = definition?.SimStartTime ?? startedAt,

            // Snapshot the definition's asset pool so the run's universe is fixed even if the
            // definition is edited later. Null => the engine runs the full static grid.
            UniverseSymbolsJson = definition?.UniverseSymbolsJson,

            // Snapshot the news policy the same way (no definition => the classic tape).
            NewsMode = definition?.NewsMode ?? NewsMode.OpenRandom,
            NewsSpawnIntervalTicks = definition?.NewsSpawnIntervalTicks,
            TicksPerTurn = definition?.TicksPerTurn,
            StoriesPerWave = definition?.StoriesPerWave,
            ActionWindowMode = definition?.ActionWindowMode,
            ActionWindowSeconds = definition?.ActionWindowSeconds,
        };
    }

    private static decimal ResolveStartingCash(SessionDefinition? definition)
        => definition?.StartingCash is > 0 ? definition.StartingCash : PortfolioDefaults.StartingCash;

    private static int ResolveMaxTrades(SessionDefinition? definition)
        => definition?.MaxTradesPerRun is > 0 ? definition.MaxTradesPerRun : DefaultMaxTradesPerRun;

    // Free-play seeds only need uniqueness, not a pinned algorithm — the seed is RESOLVED here
    // and stored; determinism starts from the stored value.
    private static long DrawRandomSeed()
    {
        Span<byte> _SeedBytes = stackalloc byte[8];
        RandomNumberGenerator.Fill(_SeedBytes);
        return BitConverter.ToInt64(_SeedBytes);
    }

    #endregion
}
