using MarketSimApi.Application.Simulation;

namespace MarketSimApi.Application.Features.Sessions.Definitions;

// Shared validation bounds for authoring a game-type. The tick-rate bounds mirror the host's
// runtime clamp (SessionDefinitionRules / SessionHost) so a definition can never be
// authored at a rate the host would silently clamp at run time.
public static class SessionDefinitionRules
{
    public const int MinTickRateMs = 25;
    public const int MaxTickRateMs = 2000;

    // v1 asset-pool bounds: select from the existing static grid only (admin-defined custom
    // tickers are a later ticket). A market needs at least two instruments to be interesting.
    public const int MinUniverseSymbols = 2;
    public const int MaxUniverseSymbols = 12;

    // OpenRandom spawn cadence (average ticks between shocks per ticker). 1 = a roll every tick
    // (frenetic but valid); the ceiling just keeps typos out of the catalogue.
    public const int MinNewsSpawnIntervalTicks = 1;
    public const int MaxNewsSpawnIntervalTicks = 100_000;

    // TurnBased schedule + pacing bounds.
    public const int MinTicksPerTurn = 1;
    public const int MaxTicksPerTurn = 100_000;
    public const int MinStoriesPerWave = 1;
    public const int MaxStoriesPerWave = 12;
    public const int MinActionWindowSeconds = 1;
    public const int MaxActionWindowSeconds = 600;

    // Player-layer knobs (never fingerprinted — they shape the player's account, not the market).
    // Bankroll bounds keep a game playable; the trade ceiling keeps typos out of the cap.
    public const decimal MinStartingCash = 1_000m;
    public const decimal MaxStartingCash = 10_000_000m;
    public const int MinTradesPerRun = 1;
    public const int MaxTradesPerRunCeiling = 100_000;

    // A universe is valid when it is null (=> full static grid) OR a distinct, in-bounds list of
    // codes that all resolve to known symbols. Order is preserved as-authored (determinism input).
    public static bool IsValidUniverse(IReadOnlyList<string>? codes)
    {
        if (codes is null)
            return true;

        if (codes.Count < MinUniverseSymbols || codes.Count > MaxUniverseSymbols)
            return false;

        var _Seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var _Code in codes)
        {
            if (!_Seen.Add(_Code))
                return false;
            if (!TradingSymbol.TryFromCode(_Code, out _))
                return false;
        }

        return true;
    }
}
