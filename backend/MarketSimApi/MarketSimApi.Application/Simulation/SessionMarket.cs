using System.Collections.Concurrent;
using MarketSimApi.Application.Simulation.Determinism;
using MarketSimApi.Application.Simulation.Trading;

namespace MarketSimApi.Application.Simulation;

// Owns one game session's market: a fixed universe of instruments (the 4x3 sector grid), a
// tick-indexed simulation clock, and the live news-shock engine. Each Step() advances exactly
// ONE tick — a fixed quantum of market activity — ages and spawns shocks, works out the net
// directional pressure on every instrument (baseline sector correlation + shocks + flow-on),
// and steps all 12 books along the one timeline.
//
// TIME MODEL: how much simulated calendar time a tick represents (SimSpanPerTick) is a fixed
// per-definition constant, and how fast ticks are paced in wall-time (the tick RATE) lives
// entirely outside this class. The market path is a pure function of (seed, span, tick index).
//
// DETERMINISM: everything random comes from streams derived off the scenario seed; everything
// time-stamped comes from the simulation clock; all collections iterate in a fixed order. Two
// runs from the same SessionMarketConfig produce a bit-identical tick stream — UNTIL a player
// acts. Players trade in the same books as the bots, so the first player order legitimately
// makes the run their own; the seed guarantee is "identical world absent player engagement",
// which is what seeded scoring compares against. Not thread-safe; pumped from a single loop —
// hub threads only ever touch the player-command queues.
public sealed class SessionMarket
{
    #region - - - Fields - - -

    // The instrument universe lives in the TradingSymbol / MarketSector smart enumerations
    // (one typed grid, no raw string tuples); per-definition universes later mean resolving
    // that list from the DB / SessionDefinition instead.

    // Opening prices land in [MinOpeningPrice, MaxOpeningPrice).
    private const double MinOpeningPrice = 20.0;
    private const double MaxOpeningPrice = 200.0;

    // Baseline sector correlation: each tick every stock in a sector shares a small common random
    // push (in pressure units, [-1, 1]) so a sector drifts together even between shocks.
    private const double BaselineSectorPressure = 0.12;

    // When a shock hits one stock, its sector peers feel this fraction of the same directional
    // push — the shock's own-sector correlation, on top of the cross-sector flow-on vectors.
    private const double SameSectorPropagation = 0.5;

    // Shock lifetimes are defined in TICKS, so news action feels the same at every time horizon:
    // a template's simulated duration converts to ticks clamped into [Min, Max]DurationTicks.
    // (Spawn cadence lives on the session's NewsArrivalPolicy — a definition knob, not a const.)
    private const int MinShockDurationTicks = 8;
    private const int MaxShockDurationTicks = 240;

    private readonly IReadOnlyList<MarketSimulation> Instruments;

    // Symbol lookup for player-order routing. Built once in the constructor and never mutated,
    // so HasInstrument is safe from hub threads.
    private readonly IReadOnlyDictionary<string, MarketSimulation> InstrumentsBySymbol;

    // Which instrument each live player order belongs to, so a cancel (which only carries the
    // order id) can be routed without asking every book. Hub threads add/read; entries retire
    // when their order reaches a terminal state.
    private readonly ConcurrentDictionary<Guid, string> PlayerOrderSymbolByTicketId = new();

    // Ordered lists (universe order / instrument order) so every per-tick draw and every pressure
    // sum happens in the same sequence on every run.
    private readonly IReadOnlyList<(MarketSector Sector, IRandomSource PressureStream)> SectorPressureStreams;
    private readonly IReadOnlyList<(MarketSimulation Instrument, IRandomSource SpawnStream, IRandomSource SelectStream)> ShockRollsByInstrument;

    private readonly IReadOnlyDictionary<string, List<ShockTemplate>> ShockCatalogueBySector;

    // Ordinal-sorted so iteration order never depends on insertion history.
    private readonly SortedDictionary<string, ActiveShock> ActiveShockByTicker = new(StringComparer.Ordinal);

    private readonly TimeSpan SimSpanPerTick;

    // How news arrives in this session (mode + spawn cadence) — an engine input, part of the
    // scenario. Resolved once at construction; Default = today's continuous tape.
    private readonly NewsArrivalPolicy NewsPolicy;

    private DateTime m_SimulationClock;
    private long m_TickIndex;

    // Set when a TurnBased wave fires inside the latest Step; the host consumes it once.
    private NewsWaveBatch? m_LastWave;

    #endregion

    #region - - - Constructors - - -

    public SessionMarket(SessionMarketConfig config, IReadOnlyList<ShockTemplate> shockCatalogue)
    {
        this.m_SimulationClock = config.SimulationStartTime;
        this.SimSpanPerTick = config.SimSpanPerTick;
        this.NewsPolicy = config.NewsPolicy ?? NewsArrivalPolicy.Default;

        // Group the catalogue for per-sector draws. Input order (by event id) is preserved inside
        // each sector list, so template selection indexes are stable across runs.
        this.ShockCatalogueBySector = shockCatalogue
            .GroupBy(template => template.Sector)
            .ToDictionary(sectorGroup => sectorGroup.Key, sectorGroup => sectorGroup.ToList());

        // Each instrument carries two pre-derived random streams for the news engine: a SPAWN
        // stream (rolled every tick in SpawnDueShocks to decide "does a shock start here?")
        // and a SELECT stream (rolled only when a spawn succeeds, to pick which catalogue
        // template plays). They are separate, per-symbol streams so one ticker's shock timing
        // never disturbs another's draws.
        // The population recipe for every book in this session — per-definition mixes plug
        // in here once SessionDefinition carries one.
        var _BotMix = config.BotMix ?? BotMix.Default;

        // The tradable universe: the definition's ordered asset pool, or the full static grid when
        // none is set (legacy definitions / free play). Iteration order is determinism-critical —
        // the per-symbol opening-price and shock streams are derived in this order.
        var _Universe = config.Universe ?? TradingSymbol.All;

        var _Instruments = new List<MarketSimulation>(_Universe.Count);
        var _ShockRolls = new List<(MarketSimulation, IRandomSource, IRandomSource)>(_Universe.Count);
        foreach (var _TradingSymbol in _Universe)
        {
            var _OpeningPriceStream = config.ScenarioSeed.CreateStream("opening-price", _TradingSymbol.Code);
            var _OpeningPrice = Math.Round(
                (decimal)(MinOpeningPrice + _OpeningPriceStream.NextDouble() * (MaxOpeningPrice - MinOpeningPrice)), 2);

            var _Instrument = new MarketSimulation(config.ScenarioSeed, _BotMix, _TradingSymbol, _OpeningPrice, config.SimulationStartTime);
            _Instruments.Add(_Instrument);
            _ShockRolls.Add((
                _Instrument,
                config.ScenarioSeed.CreateStream("shock-spawn", _TradingSymbol.Code),
                config.ScenarioSeed.CreateStream("shock-select", _TradingSymbol.Code)));
        }

        this.Instruments = _Instruments;
        this.InstrumentsBySymbol = _Instruments.ToDictionary(instrument => instrument.Symbol, StringComparer.Ordinal);
        this.ShockRollsByInstrument = _ShockRolls;

        var _SectorStreams = new List<(MarketSector, IRandomSource)>();
        foreach (var _Sector in MarketSector.All)
            _SectorStreams.Add((_Sector, config.ScenarioSeed.CreateStream("sector-pressure", _Sector.Name)));

        this.SectorPressureStreams = _SectorStreams;
    }

    #endregion

    #region - - - Properties - - -

    // Where the market sits on its tick timeline (counts warm-up ticks too). Portfolio
    // snapshots are stamped with this, so a replay can re-run the seed to the same index.
    public long TickIndex => this.m_TickIndex;

    #endregion

    #region - - - Methods - - -

    // The wave produced by the most recent Step, if any. Cleared on read so the host emits once.
    public NewsWaveBatch? ConsumeLastWave()
    {
        var _Wave = this.m_LastWave;
        this.m_LastWave = null;
        return _Wave;
    }

    // Advance the market exactly one tick: age/spawn shocks, resolve each stock's net
    // directional pressure, then step its book with that pressure.
    public SessionTick Step()
    {
        this.m_LastWave = null;
        this.m_TickIndex++;
        this.m_SimulationClock += this.SimSpanPerTick;

        var _SharedTickContext = new TickContext(this.m_SimulationClock, this.SimSpanPerTick, 0d, this.m_TickIndex);

        this.ExpireFinishedShocks();
        this.SpawnDueShocks();

        var _BaselineSectorPressure = this.RollBaselineSectorPressure();

        var _InstrumentTicks = new List<MarketTick>(this.Instruments.Count);
        foreach (var _Instrument in this.Instruments)
        {
            var _NetPressure = this.ResolvePressure(_Instrument, _BaselineSectorPressure);
            var _InstrumentContext = _SharedTickContext with { DriftPressure = _NetPressure };
            var _InstrumentShockView = this.ActiveShockByTicker.TryGetValue(_Instrument.Symbol, out var _ActiveShock)
                ? _ActiveShock.ToView(this.m_TickIndex, this.SimSpanPerTick.TotalSeconds)
                : null;

            _InstrumentTicks.Add(_Instrument.Step(_InstrumentContext, _InstrumentShockView));
        }

        return new SessionTick(this.m_SimulationClock, _InstrumentTicks);
    }

    // The opening frame: current books with no fresh activity or shocks, so a joiner sees the
    // whole grid at once instead of waiting for the first trade.
    public SessionTick Snapshot()
    {
        var _InstrumentTicks = new List<MarketTick>(this.Instruments.Count);
        foreach (var _Instrument in this.Instruments)
            _InstrumentTicks.Add(_Instrument.Snapshot());

        return new SessionTick(this.m_SimulationClock, _InstrumentTicks);
    }

    // Whether a symbol trades in this session — the hub's placement-time sanity check.
    // Safe from any thread: the lookup is immutable after construction.
    public bool HasInstrument(string symbol) => this.InstrumentsBySymbol.ContainsKey(symbol);

    // Route a player order to its instrument's queue; it enters the shared book inside the
    // next Step(). Hub-thread safe. The symbol map lets a later cancel find the instrument.
    public void SubmitPlayerOrder(PlayerOrderTicket ticket)
    {
        if (!this.InstrumentsBySymbol.TryGetValue(ticket.Symbol, out var _Instrument))
            throw new ArgumentException($"Unknown symbol '{ticket.Symbol}' for this session.", nameof(ticket));

        this.PlayerOrderSymbolByTicketId[ticket.ID] = ticket.Symbol;
        _Instrument.QueuePlayerOrder(ticket);
    }

    // Route a player cancel to the owning instrument. Unknown or already-terminal ids no-op.
    public void CancelPlayerOrder(Guid orderId, Guid userId)
    {
        if (this.PlayerOrderSymbolByTicketId.TryGetValue(orderId, out var _Symbol)
            && this.InstrumentsBySymbol.TryGetValue(_Symbol, out var _Instrument))
            _Instrument.QueuePlayerCancel(orderId, userId);
    }

    // Collect the player-order lifecycle events the last Step produced across all books
    // (sim-loop thread, right after Step). Terminal orders leave the cancel-routing map here.
    public IReadOnlyList<PlayerOrderEvent> DrainPlayerOrderEvents()
    {
        List<PlayerOrderEvent>? _Events = null;
        foreach (var _Instrument in this.Instruments)
        {
            var _Drained = _Instrument.DrainPlayerEvents();
            if (_Drained.Count == 0)
                continue;

            (_Events ??= new List<PlayerOrderEvent>()).AddRange(_Drained);
        }

        if (_Events is null)
            return [];

        foreach (var _Event in _Events)
        {
            if (_Event.Ticket.Status != Domain.Entities.PlayerOrderStatus.Working)
                this.PlayerOrderSymbolByTicketId.TryRemove(_Event.Ticket.ID, out _);
        }

        return _Events;
    }

    // Teardown sweep across every book — cancel resting orders, disarm triggers, return the
    // resulting events for the final journal write. Only call once stepping has stopped.
    public IReadOnlyList<PlayerOrderEvent> CancelAllPlayerOrders(string reason)
    {
        foreach (var _Instrument in this.Instruments)
            _Instrument.CancelAllPlayerOrders(reason);

        return this.DrainPlayerOrderEvents();
    }

    // Drop shocks whose tick lifetime has elapsed.
    private void ExpireFinishedShocks()
    {
        var _FinishedTickers = this.ActiveShockByTicker
            .Where(shockEntry => shockEntry.Value.HasExpired(this.m_TickIndex))
            .Select(shockEntry => shockEntry.Key)
            .ToList();

        foreach (var _FinishedTicker in _FinishedTickers)
            this.ActiveShockByTicker.Remove(_FinishedTicker);
    }

    // Arrival schedule for this tick. OpenRandom rolls every ticker every tick; TurnBased
    // withholds until a turn boundary then releases StoriesPerWave; None never spawns.
    private void SpawnDueShocks()
    {
        // News off => the engine never spawns and the spawn/select streams go deliberately
        // UNCONSUMED. Per-purpose stream independence makes that safe: no other draw sequence
        // (prices, bots, sectors) shifts, so None is a clean baseline, not "OpenRandom minus
        // the shocks it would have rolled".
        if (this.NewsPolicy.Mode == Domain.Entities.NewsMode.None)
            return;

        if (this.NewsPolicy.Mode == Domain.Entities.NewsMode.TurnBased)
        {
            this.SpawnTurnBasedWave();
            return;
        }

        var _SpawnProbability = 1.0 / this.NewsPolicy.SpawnIntervalTicks;

        foreach (var (_Instrument, _SpawnStream, _SelectStream) in this.ShockRollsByInstrument)
        {
            var _SpawnRoll = _SpawnStream.NextDouble();

            if (this.ActiveShockByTicker.ContainsKey(_Instrument.Symbol))
                continue;
            if (_SpawnRoll >= _SpawnProbability)
                continue;
            if (!this.ShockCatalogueBySector.TryGetValue(_Instrument.Sector, out var _SectorTemplates) || _SectorTemplates.Count == 0)
                continue;

            var _ChosenTemplate = _SectorTemplates[_SelectStream.NextInt(0, _SectorTemplates.Count)];
            this.ActiveShockByTicker[_Instrument.Symbol] = new ActiveShock(
                _ChosenTemplate,
                _Instrument.Symbol,
                _Instrument.Sector,
                this.m_TickIndex,
                this.ToDurationTicks(_ChosenTemplate.DurationSeconds));
        }
    }

    // Scheduled waves: at every TicksPerTurn boundary, release StoriesPerWave shocks drawn from
    // the seeded catalogue. Eligible tickers are ranked by a fresh spawn-stream roll so the
    // batch is deterministic but not trivially "first N in grid order".
    private void SpawnTurnBasedWave()
    {
        var _TicksPerTurn = this.NewsPolicy.TicksPerTurn;
        if (_TicksPerTurn <= 0 || this.m_TickIndex % _TicksPerTurn != 0)
            return;

        var _Eligible = new List<(MarketSimulation Instrument, IRandomSource SpawnStream, IRandomSource SelectStream)>();
        foreach (var _Roll in this.ShockRollsByInstrument)
        {
            if (this.ActiveShockByTicker.ContainsKey(_Roll.Instrument.Symbol))
                continue;
            if (!this.ShockCatalogueBySector.TryGetValue(_Roll.Instrument.Sector, out var _Templates) || _Templates.Count == 0)
                continue;
            _Eligible.Add(_Roll);
        }

        if (_Eligible.Count == 0)
            return;

        var _Picked = _Eligible
            .Select(entry => (entry, Roll: entry.SpawnStream.NextDouble()))
            .OrderBy(ranked => ranked.Roll)
            .ThenBy(ranked => ranked.entry.Instrument.Symbol, StringComparer.Ordinal)
            .Take(this.NewsPolicy.StoriesPerWave)
            .Select(ranked => ranked.entry)
            .ToList();

        var _Stories = new List<ActiveShockView>(_Picked.Count);
        foreach (var (_Instrument, _, _SelectStream) in _Picked)
        {
            var _SectorTemplates = this.ShockCatalogueBySector[_Instrument.Sector];
            var _ChosenTemplate = _SectorTemplates[_SelectStream.NextInt(0, _SectorTemplates.Count)];
            var _Shock = new ActiveShock(
                _ChosenTemplate,
                _Instrument.Symbol,
                _Instrument.Sector,
                this.m_TickIndex,
                this.ToDurationTicks(_ChosenTemplate.DurationSeconds));
            this.ActiveShockByTicker[_Instrument.Symbol] = _Shock;
            _Stories.Add(_Shock.ToView(this.m_TickIndex, this.SimSpanPerTick.TotalSeconds));
        }

        this.m_LastWave = new NewsWaveBatch((int)(this.m_TickIndex / _TicksPerTurn), _Stories);
    }

    // A template's simulated duration converted into this session's tick units, clamped so a
    // shock always plays out over a readable number of ticks whatever the time horizon.
    private int ToDurationTicks(int durationSeconds)
        => Math.Clamp(
            (int)Math.Round(durationSeconds / this.SimSpanPerTick.TotalSeconds),
            MinShockDurationTicks,
            MaxShockDurationTicks);

    // A fresh common random push per sector for this tick — the baseline correlation. Drawn in
    // fixed sector-declaration order from per-sector streams.
    private Dictionary<MarketSector, double> RollBaselineSectorPressure()
    {
        var _PressureBySector = new Dictionary<MarketSector, double>(this.SectorPressureStreams.Count);
        foreach (var (_Sector, _PressureStream) in this.SectorPressureStreams)
            _PressureBySector[_Sector] = (_PressureStream.NextDouble() * 2 - 1) * BaselineSectorPressure;

        return _PressureBySector;
    }

    // The net directional pressure on one instrument this tick: its sector's baseline push, plus
    // every active shock's contribution — full force on the shocked ticker, a share to its sector
    // peers, and flow-on to the sectors named in the shock's vectors. Shocks iterate in ticker
    // order (sorted dictionary), so the floating-point sum is identical on every run.
    private double ResolvePressure(MarketSimulation instrument, IReadOnlyDictionary<MarketSector, double> baselineSectorPressure)
    {
        var _Pressure = baselineSectorPressure.TryGetValue(instrument.Identity.Sector, out var _Baseline) ? _Baseline : 0d;

        foreach (var _ActiveShock in this.ActiveShockByTicker.Values)
        {
            if (_ActiveShock.TickerSymbol == instrument.Symbol)
            {
                _Pressure += _ActiveShock.DirectionalPressure;
                continue;
            }

            if (_ActiveShock.TickerSector == instrument.Sector)
                _Pressure += _ActiveShock.DirectionalPressure * SameSectorPropagation;

            if (_ActiveShock.Template.SectorFlowOn.TryGetValue(instrument.Sector, out var _FlowOnCoefficient))
                _Pressure += _ActiveShock.DirectionalPressure * _FlowOnCoefficient;
        }

        return Math.Clamp(_Pressure, -1d, 1d);
    }

    #endregion
}
