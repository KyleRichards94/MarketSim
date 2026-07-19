using MarketSimApi.Application.Simulation;
using MarketSimApi.Application.Simulation.Determinism;
using MarketSimApi.Application.Simulation.Portfolios;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Sessions;

// The resolved configuration for one trading-session RUN, loaded from its snapshotted
// TradingSession row. Legacy fallbacks for pre-definition rows live here — once — instead
// of being re-copied across JoinSessionResponse, the hub, and portfolio registration.
public sealed record SessionRun(
    Guid SessionID,
    DateTime StartedAt,
    Guid? DefinitionID,
    long Seed,
    DateTime SimStartTime,
    double SimSpanPerTickSeconds,
    int TickRateMs,
    bool TickRateLocked,
    int? TickBudget,
    decimal StartingCash,
    int MaxTradesPerRun,
    string? UniverseSymbolsJson,
    NewsMode NewsMode,
    int? NewsSpawnIntervalTicks,
    int? TicksPerTurn,
    int? StoriesPerWave,
    ActionWindowMode? ActionWindowMode,
    int? ActionWindowSeconds)
{
    #region - - - Constants - - -

    // Pre-definition rows may have zeros on the DB row; these match the old JoinSessionInteractor fallbacks.
    private const double LegacyDefaultSimSpanSeconds = 1.0;
    private const int LegacyDefaultTickRateMs = 500;
    private const int DefaultMaxTradesPerRun = 10_000;

    #endregion

    #region - - - Properties - - -

    public PlayerRunPolicy PlayerPolicy => new(this.StartingCash, this.MaxTradesPerRun);

    #endregion

    #region - - - Methods - - -

    public static SessionRun From(TradingSession session)
    {
        var _ResolvedSeed = session.Seed ?? BitConverter.ToInt64(session.ID.ToByteArray(), 0);
        var _SimStart = session.SimStartTime == default ? session.StartedAt : session.SimStartTime;
        var _SimSpan = session.SimSpanPerTickSeconds > 0 ? session.SimSpanPerTickSeconds : LegacyDefaultSimSpanSeconds;
        var _TickRate = session.TickRateMs > 0 ? session.TickRateMs : LegacyDefaultTickRateMs;
        var _StartingCash = session.StartingCash > 0 ? session.StartingCash : PortfolioDefaults.StartingCash;
        var _MaxTrades = session.MaxTradesPerRun > 0 ? session.MaxTradesPerRun : DefaultMaxTradesPerRun;

        return new SessionRun(
            session.ID,
            session.StartedAt,
            session.DefinitionID,
            _ResolvedSeed,
            _SimStart,
            _SimSpan,
            _TickRate,
            session.TickRateLocked,
            session.TickBudget,
            _StartingCash,
            _MaxTrades,
            session.UniverseSymbolsJson,
            session.NewsMode,
            session.NewsSpawnIntervalTicks,
            session.TicksPerTurn,
            session.StoriesPerWave,
            session.ActionWindowMode,
            session.ActionWindowSeconds);
    }

    // Engine-only view: seed, sim epoch, span, universe, and news arrival. Pacing and portfolio
    // knobs stay on this record but never cross into SessionMarketConfig.
    public SessionMarketConfig ToMarketConfig(ulong catalogueHash)
    {
        var _ScenarioSeed = new SimulationSeed(unchecked((ulong)this.Seed), catalogueHash);

        return new SessionMarketConfig(
            _ScenarioSeed,
            this.SimStartTime,
            TimeSpan.FromSeconds(this.SimSpanPerTickSeconds),
            BotMix: null,
            Universe: UniverseResolver.Resolve(this.UniverseSymbolsJson),
            NewsPolicy: NewsArrivalPolicy.Resolve(
                this.NewsMode, this.NewsSpawnIntervalTicks, this.TicksPerTurn, this.StoriesPerWave));
    }

    #endregion
}
