using System.Collections.Concurrent;
using System.Text.Json;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Features.Sessions.Join;
using MarketSimApi.Application.Simulation;
using MarketSimApi.Application.Simulation.Determinism;
using MarketSimApi.Application.Simulation.Loading;
using MarketSimApi.Application.Simulation.Portfolios;
using MarketSimApi.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.SignalR;

namespace MarketSimApi.Hubs;

// Live stream for a trading session. Callers join by session id; everyone on the same session
// shares ONE running market (all 12 instruments, broadcast to a SignalR group) rather than each
// connection spinning up its own. The first join starts the market; the last to leave stops it.
//
// TIME MODEL — the SIM loop and the BROADCAST loop are decoupled:
// - The sim loop advances the market one tick per TickRateMs of wall time (the user's pacing
//   knob in free play, locked for competitions, clamped to server bounds either way). The tick
//   rate can never change the market itself — the market path is seed + tick index.
// - The broadcast loop sends at most one frame per MinBroadcastIntervalMs, COALESCING every
//   tick since the last frame into one aggregated payload. Cranking the tick rate therefore
//   speeds the market up without multiplying network egress; slow clients get chunkier frames
//   instead of a growing backlog.
// PORTFOLIOS — every connection can watch, but an AUTHENTICATED joiner also gets their account:
// one portfolio per (user, session), opened on first join and re-attached on rejoin. After each
// broadcast frame the account is marked-to-market and streamed to its owner ("PortfolioUpdate"),
// and changed frames are journaled as tick-stamped PortfolioSnapshot rows — the replay reel.
public class SessionHub(
    ISender sender,
    INewsEventRepository newsEventRepository,
    IUserRepository userRepository,
    ISessionPortfolioRepository portfolioRepository,
    IPortfolioSnapshotWriter snapshotWriter) : Hub
{
    #region - - - Fields - - -

    // Server-side safety clamps on the pacing knob, and the fastest the hub will ever push
    // frames to clients regardless of how fast the sim is ticking.
    private const int MinTickRateMs = 25;
    private const int MaxTickRateMs = 2000;
    private const int MinBroadcastIntervalMs = 100;

    // Egress cap: a coalesced frame carries at most this many orders/trades per instrument
    // (most recent kept) so a fast tick rate cannot produce unbounded frame sizes.
    private const int MaxActivityRowsPerInstrument = 300;

    // The running market for each active session, keyed by session id.
    private static readonly ConcurrentDictionary<Guid, RunningSession> s_RunningSessions = new();

    // Remembers which session each connection joined, so OnDisconnected can clean up.
    private static readonly ConcurrentDictionary<string, Guid> s_SessionIdByConnectionId = new();

    private readonly ISender Sender = sender;
    private readonly INewsEventRepository NewsEventRepository = newsEventRepository;
    private readonly IUserRepository UserRepository = userRepository;
    private readonly ISessionPortfolioRepository PortfolioRepository = portfolioRepository;
    private readonly IPortfolioSnapshotWriter SnapshotWriter = snapshotWriter;

    #endregion

    #region - - - Methods - - -

    // Join reads top to bottom: resolve the run's configuration, subscribe this connection to its
    // broadcast group, make sure the market is running, and count this connection in. The first
    // join triggers the warm-up (LoadSessionService fast-tracks the pre-game ticks, with progress
    // broadcast to the group); EVERY joiner then receives the finished SessionWarmup payload
    // before ticks mean anything to it — the client gates its stream on that arrival.
    public async Task JoinSession(Guid sessionId)
    {
        var _RunConfiguration = await this.ResolveRunConfigurationAsync(sessionId);

        await this.Groups.AddToGroupAsync(Context.ConnectionId, GroupName(sessionId));
        s_SessionIdByConnectionId[Context.ConnectionId] = sessionId;

        var _Session = await this.GetOrStartSessionAsync(sessionId, _RunConfiguration);
        _Session.AddSubscriber();

        await this.RegisterPortfolioAsync(_Session, sessionId);

        var _Warmup = await _Session.WarmupCompleted;
        await this.Clients.Caller.SendAsync("SessionWarmup", _Warmup);
    }

    // Attach the caller's portfolio to the running session. Anonymous connections spectate —
    // no account, no PortfolioUpdate stream. A first join opens the DB row (flat starting cash
    // for fairness); a rejoin re-attaches to the live state already in the session, so open
    // positions survive a reconnect. A token naming a deleted user quietly spectates too.
    private async Task RegisterPortfolioAsync(RunningSession session, Guid sessionId)
    {
        var _UserKey = Context.UserIdentifier;
        if (string.IsNullOrEmpty(_UserKey))
            return;

        var _User = await this.UserRepository.FindByUserNameOrEmailAsync(_UserKey, Context.ConnectionAborted);
        if (_User is null)
            return;

        var _PortfolioRow = await this.PortfolioRepository.GetOrCreateAsync(
            sessionId, _User.ID, PortfolioDefaults.StartingCash, Context.ConnectionAborted);

        session.RegisterPortfolio(
            new SessionPortfolioState(_PortfolioRow.ID, _User.ID, _PortfolioRow.StartingCash, _PortfolioRow.Cash, _PortfolioRow.RealizedPnL),
            this.Clients.User(_UserKey));
    }

    // Set the wall-clock pacing for the caller's session — rejected when the run's tick-rate
    // policy locked it (competitions share one decision cadence), clamped to server bounds
    // otherwise. Never affects the market path, only how fast it plays.
    public Task SetTickRate(int milliseconds)
    {
        if (s_SessionIdByConnectionId.TryGetValue(Context.ConnectionId, out var _SessionId)
            && s_RunningSessions.TryGetValue(_SessionId, out var _Session))
        {
            if (!_Session.TrySetTickRate(Math.Clamp(milliseconds, MinTickRateMs, MaxTickRateMs)))
                throw new HubException("This session's tick rate is locked by its game type.");
        }

        return Task.CompletedTask;
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (s_SessionIdByConnectionId.TryRemove(Context.ConnectionId, out var _SessionId))
        {
            await this.Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(_SessionId));

            // The last subscriber to leave stops the market and its loops.
            if (s_RunningSessions.TryGetValue(_SessionId, out var _Session) && _Session.RemoveSubscriber() == 0)
            {
                s_RunningSessions.TryRemove(_SessionId, out _);
                _Session.Stop();
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    // Validates the session exists and returns the configuration snapshotted onto its run row.
    private async Task<JoinSessionResponse> ResolveRunConfigurationAsync(Guid sessionId)
    {
        var _JoinResult = await this.Sender.Send(new JoinSessionInputPort(sessionId));
        if (_JoinResult.IsFailure)
            throw new HubException(_JoinResult.Error!.Message);

        return _JoinResult.Value;
    }

    // Return the session's running market, starting it on the first join. If two connections race
    // to be first, both build a market but only the one that wins the dictionary starts its loops;
    // the other is discarded unused.
    private async Task<RunningSession> GetOrStartSessionAsync(Guid sessionId, JoinSessionResponse runConfiguration)
    {
        if (s_RunningSessions.TryGetValue(sessionId, out var _AlreadyRunning))
            return _AlreadyRunning;

        var _NewSession = await this.BuildSessionAsync(sessionId, runConfiguration);
        var _Session = s_RunningSessions.GetOrAdd(sessionId, _NewSession);

        if (ReferenceEquals(_Session, _NewSession))
            _Session.Start();

        return _Session;
    }

    // Build the market for a run from its snapshot. The shock catalogue is read from the DB here
    // — on the server, at session start, in stable ID order — and fingerprinted into the seed, so
    // the same published seed against an edited catalogue is detectably a different scenario.
    // The client never fetches news events at runtime; shocks arrive only on the stream.
    private async Task<RunningSession> BuildSessionAsync(Guid sessionId, JoinSessionResponse runConfiguration)
    {
        var _NewsEvents = await this.NewsEventRepository.AllAsync(Context.ConnectionAborted);
        var _ShockCatalogue = _NewsEvents.Select(ShockTemplate.FromEntity).ToList();
        var _CatalogueHash = ShockCatalogueHasher.Hash(_ShockCatalogue);

        var _ScenarioSeed = new SimulationSeed(unchecked((ulong)runConfiguration.Seed), _CatalogueHash);
        var _MarketConfig = new SessionMarketConfig(
            _ScenarioSeed,
            runConfiguration.SimStartTime,
            TimeSpan.FromSeconds(runConfiguration.SimSpanPerTickSeconds));

        var _Market = new SessionMarket(_MarketConfig, _ShockCatalogue);
        var _Subscribers = this.Clients.Group(GroupName(sessionId));

        return new RunningSession(
            _Market,
            _Subscribers,
            this.SnapshotWriter,
            runConfiguration.SimSpanPerTickSeconds,
            Math.Clamp(runConfiguration.TickRateMs, MinTickRateMs, MaxTickRateMs),
            runConfiguration.TickRateLocked,
            runConfiguration.TickBudget);
    }

    private static string GroupName(Guid sessionId) => $"session:{sessionId}";

    #endregion

    #region - - - Nested Types - - -

    // One session's live market plus the background work that runs it: the WARM-UP (fast-tracks
    // the pre-game ticks before anything streams), then the SIM loop (advances one tick per
    // TickRateMs) and the BROADCAST loop (ships coalesced frames at a bounded rate). Created on
    // the first join and shared by every connection on the session; a subscriber count tracks
    // how many are still connected so the loops can stop once the last one leaves.
    private sealed class RunningSession(SessionMarket market, IClientProxy subscribers, IPortfolioSnapshotWriter snapshotWriter, double simSpanPerTickSeconds, int initialTickRateMs, bool tickRateLocked, int? tickBudget)
    {
        #region - - - Fields - - -

        // Journal pacing: a batch is written once it holds this many rows, or when anything has
        // waited this long — so replays lag live play by seconds at most without a DB round
        // trip per frame.
        private const int SnapshotFlushBatchSize = 25;
        private static readonly TimeSpan SnapshotFlushInterval = TimeSpan.FromSeconds(5);

        // Snapshot JSON follows the wire casing so replay payloads parse like live ones.
        private static readonly JsonSerializerOptions s_SnapshotJsonOptions = new(JsonSerializerDefaults.Web);

        private readonly SessionMarket Market = market;
        private readonly IClientProxy Subscribers = subscribers;
        private readonly IPortfolioSnapshotWriter SnapshotWriter = snapshotWriter;
        private readonly double SimSpanPerTickSeconds = simSpanPerTickSeconds;
        private readonly bool TickRateLocked = tickRateLocked;
        private readonly int? TickBudget = tickBudget;
        private readonly CancellationTokenSource StoppingSource = new();

        // The live accounts playing this session, keyed by user id. Registered on join, kept
        // across reconnects, valued after every shipped frame.
        private readonly ConcurrentDictionary<Guid, RegisteredPortfolio> PortfoliosByUserId = new();

        // Journaled-but-unwritten snapshot rows, and when the journal last hit the database.
        private readonly object m_SnapshotLock = new();
        private readonly List<PortfolioSnapshot> m_PendingSnapshots = new();
        private DateTime m_LastSnapshotFlushUtc = DateTime.UtcNow;

        // Completes when the warm-up finishes; every joiner awaits this to receive the pre-game
        // history, however long after market open it arrives.
        private readonly TaskCompletionSource<SessionWarmupView> WarmupSource =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        // Ticks produced by the sim loop but not yet shipped — the coalescing buffer. The tick
        // index rides along under the same lock so a shipped frame always knows exactly where
        // on the timeline it ends (portfolio snapshots are stamped with it).
        private readonly object m_PendingLock = new();
        private List<SessionTick> m_PendingTicks = new();
        private long m_LatestTickIndex;

        private volatile int m_TickRateMs = initialTickRateMs;
        private volatile bool m_SimFinished;
        private int m_SubscriberCount;

        #endregion

        #region - - - Methods - - -

        public Task<SessionWarmupView> WarmupCompleted => this.WarmupSource.Task;

        public void Start() => _ = this.RunSessionAsync();

        // THE SESSION LIFECYCLE: warm up first, then run the loops. The warm-up fast-tracks the
        // pre-game ticks (broadcasting progress beats to the group so joiners can animate their
        // loading bars) and publishes the SessionWarmupView; only then does the market open and
        // the tick stream start. A failed/cancelled warm-up faults WarmupCompleted so joiners
        // awaiting it observe the error instead of hanging.
        private async Task RunSessionAsync()
        {
            try
            {
                var _Warmup = await new LoadSessionService().LoadAsync(
                    this.Market,
                    this.SimSpanPerTickSeconds,
                    progress => this.Subscribers.SendAsync("SessionLoadProgress", progress, this.StoppingSource.Token),
                    this.StoppingSource.Token);

                this.WarmupSource.TrySetResult(_Warmup);
            }
            catch (Exception _WarmupFailure)
            {
                this.WarmupSource.TrySetException(_WarmupFailure);
                return;
            }

            // The opening frame is captured HERE, before either loop starts, so the market is
            // never read while the sim loop is mid-step.
            var _OpeningFrame = this.Market.Snapshot();
            var _OpeningTickIndex = this.Market.TickIndex;
            this.m_LatestTickIndex = _OpeningTickIndex;

            _ = this.RunSimLoopAsync();
            _ = this.RunBroadcastLoopAsync(_OpeningFrame, _OpeningTickIndex);
        }

        public void AddSubscriber() => Interlocked.Increment(ref this.m_SubscriberCount);

        public int RemoveSubscriber() => Interlocked.Decrement(ref this.m_SubscriberCount);

        // Attach a user's account to this running session. First join creates the live state;
        // a rejoin keeps the existing state (open positions must survive a reconnect) and only
        // re-points the delivery proxy at the user's current connections.
        public void RegisterPortfolio(SessionPortfolioState freshState, IClientProxy userProxy)
            => this.PortfoliosByUserId.AddOrUpdate(
                freshState.UserID,
                _ => new RegisteredPortfolio(freshState, userProxy),
                (_, _Existing) =>
                {
                    _Existing.UserProxy = userProxy;
                    return _Existing;
                });

        // Apply a pacing change if this run's policy allows it; false = the tick rate is locked.
        public bool TrySetTickRate(int clampedMilliseconds)
        {
            if (this.TickRateLocked)
                return false;

            this.m_TickRateMs = clampedMilliseconds;
            return true;
        }

        public void Stop()
        {
            // Best-effort final flush so a walked-away-from session still keeps its replay tail.
            // Detached from the stopping token on purpose — the write must outlive the cancel.
            _ = this.FlushRemainingSnapshotsSafelyAsync();

            this.StoppingSource.Cancel();
            this.StoppingSource.Dispose();
        }

        private async Task FlushRemainingSnapshotsSafelyAsync()
        {
            try
            {
                await this.FlushSnapshotsAsync(force: true, CancellationToken.None);
            }
            catch
            {
                // Teardown is fire-and-forget; a failed final write must not become an
                // unobserved task exception.
            }
        }

        // THE SIM LOOP: advances the market one tick per TickRateMs of wall time, queueing every
        // tick for the broadcaster. Ends when the tick budget is spent or the session stops.
        private async Task RunSimLoopAsync()
        {
            var _StoppingToken = this.StoppingSource.Token;
            try
            {
                var _TicksElapsed = 0;
                while (!_StoppingToken.IsCancellationRequested)
                {
                    var _Tick = this.Market.Step();
                    lock (this.m_PendingLock)
                    {
                        this.m_PendingTicks.Add(_Tick);
                        this.m_LatestTickIndex = this.Market.TickIndex;
                    }

                    _TicksElapsed++;
                    if (this.TickBudget is { } _Budget && _TicksElapsed >= _Budget)
                        break;

                    await Task.Delay(this.m_TickRateMs, _StoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Expected when the last subscriber leaves.
            }
            finally
            {
                this.m_SimFinished = true;
            }
        }

        // THE BROADCAST LOOP: ships one coalesced frame per interval — never faster than
        // MinBroadcastIntervalMs, so cranking the tick rate cannot multiply network egress.
        // After every shipped frame the registered portfolios are marked against it, streamed
        // to their owners, and journaled to the replay log.
        private async Task RunBroadcastLoopAsync(SessionTick openingFrame, long openingTickIndex)
        {
            var _StoppingToken = this.StoppingSource.Token;
            try
            {
                // Opening frame: the seeded books, so a client sees the grid before the first trade.
                await this.SendFrameAsync(openingFrame, ticksCovered: 0, _StoppingToken);
                await this.PublishPortfoliosAsync(openingFrame, openingTickIndex, _StoppingToken);

                while (!_StoppingToken.IsCancellationRequested)
                {
                    await Task.Delay(Math.Max(this.m_TickRateMs, MinBroadcastIntervalMs), _StoppingToken);

                    List<SessionTick> _TicksToShip;
                    long _FrameTickIndex;
                    lock (this.m_PendingLock)
                    {
                        _TicksToShip = this.m_PendingTicks;
                        this.m_PendingTicks = new List<SessionTick>();
                        _FrameTickIndex = this.m_LatestTickIndex;
                    }

                    if (_TicksToShip.Count > 0)
                    {
                        var _Frame = Coalesce(_TicksToShip);
                        await this.SendFrameAsync(_Frame, _TicksToShip.Count, _StoppingToken);
                        await this.PublishPortfoliosAsync(_Frame, _FrameTickIndex, _StoppingToken);
                    }

                    await this.FlushSnapshotsAsync(force: false, _StoppingToken);

                    // A budgeted run ends once the sim is done and every tick has been shipped.
                    if (this.m_SimFinished && _TicksToShip.Count == 0)
                    {
                        await this.FlushSnapshotsAsync(force: true, _StoppingToken);
                        await this.Subscribers.SendAsync("SessionEnded", this.TickBudget ?? 0, _StoppingToken);
                        return;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Expected when the last subscriber leaves.
            }
        }

        // Value every registered account against the frame the users just watched, stream each
        // its own "PortfolioUpdate", and journal the frames whose state actually moved.
        private async Task PublishPortfoliosAsync(SessionTick frame, long frameTickIndex, CancellationToken ct)
        {
            foreach (var _Registered in this.PortfoliosByUserId.Values)
            {
                var _View = _Registered.State.MarkToMarket(frame, frameTickIndex);
                await _Registered.UserProxy.SendAsync("PortfolioUpdate", _View, ct);
                this.JournalSnapshot(_Registered, _View);
            }
        }

        // The replay journal's dedupe gate: a frame is only recorded when the account's numbers
        // moved since the last recorded frame, so an idle (all-cash) portfolio costs one row,
        // not one per frame. CapturedAt is deliberately wall-clock — it records when the moment
        // really streamed, while TickIndex/SimTime place it on the session's replayable timeline.
        private void JournalSnapshot(RegisteredPortfolio registered, PortfolioView view)
        {
            var _Signature = (view.Cash, view.Equity, view.RealizedPnL);
            if (registered.LastJournaledSignature == _Signature)
                return;

            registered.LastJournaledSignature = _Signature;

            var _Snapshot = new PortfolioSnapshot
            {
                PortfolioID = view.PortfolioID,
                TickIndex = view.TickIndex,
                SimTime = view.SimTime,
                CapturedAt = DateTime.UtcNow,
                Cash = view.Cash,
                Equity = view.Equity,
                RealizedPnL = view.RealizedPnL,
                PositionsJson = JsonSerializer.Serialize(view.Positions, s_SnapshotJsonOptions),
            };

            lock (this.m_SnapshotLock)
                this.m_PendingSnapshots.Add(_Snapshot);
        }

        // Write the journal down once a batch is worth a round trip (or immediately when
        // forced — session end and last-subscriber teardown must not drop frames).
        private async Task FlushSnapshotsAsync(bool force, CancellationToken ct)
        {
            List<PortfolioSnapshot> _SnapshotsToWrite;
            lock (this.m_SnapshotLock)
            {
                if (this.m_PendingSnapshots.Count == 0)
                    return;

                var _IntervalElapsed = DateTime.UtcNow - this.m_LastSnapshotFlushUtc >= SnapshotFlushInterval;
                if (!force && this.m_PendingSnapshots.Count < SnapshotFlushBatchSize && !_IntervalElapsed)
                    return;

                _SnapshotsToWrite = new List<PortfolioSnapshot>(this.m_PendingSnapshots);
                this.m_PendingSnapshots.Clear();
                this.m_LastSnapshotFlushUtc = DateTime.UtcNow;
            }

            await this.SnapshotWriter.WriteAsync(_SnapshotsToWrite, ct);
        }

        private Task SendFrameAsync(SessionTick tick, int ticksCovered, CancellationToken ct)
            => this.Subscribers.SendAsync(
                "SessionTick",
                new SessionFrame(tick.SimTime, this.m_TickRateMs, ticksCovered, tick.Instruments),
                ct);

        // Merge N engine ticks into one frame: latest books/prices/shocks per instrument, with
        // the ticks' orders and trades concatenated in order (capped to bound the payload).
        private static SessionTick Coalesce(IReadOnlyList<SessionTick> ticks)
        {
            var _LatestTick = ticks[^1];
            if (ticks.Count == 1)
                return _LatestTick;

            var _MergedInstruments = new List<MarketTick>(_LatestTick.Instruments.Count);
            for (var _InstrumentIndex = 0; _InstrumentIndex < _LatestTick.Instruments.Count; _InstrumentIndex++)
            {
                var _AllOrders = new List<OrderView>();
                var _AllTrades = new List<TradeView>();
                foreach (var _Tick in ticks)
                {
                    _AllOrders.AddRange(_Tick.Instruments[_InstrumentIndex].NewOrders);
                    _AllTrades.AddRange(_Tick.Instruments[_InstrumentIndex].Trades);
                }

                var _Latest = _LatestTick.Instruments[_InstrumentIndex];
                _MergedInstruments.Add(_Latest with
                {
                    NewOrders = TakeMostRecent(_AllOrders),
                    Trades = TakeMostRecent(_AllTrades),
                });
            }

            return new SessionTick(_LatestTick.SimTime, _MergedInstruments);
        }

        private static IReadOnlyList<TRow> TakeMostRecent<TRow>(List<TRow> rows)
            => rows.Count <= MaxActivityRowsPerInstrument
                ? rows
                : rows.GetRange(rows.Count - MaxActivityRowsPerInstrument, MaxActivityRowsPerInstrument);

        #endregion

        #region - - - Nested Types - - -

        // One user's live account in this session plus how to reach them. The proxy is user-
        // (not connection-) addressed and re-pointed on rejoin; the journal signature is the
        // dedupe memory for the replay log.
        private sealed class RegisteredPortfolio(SessionPortfolioState state, IClientProxy userProxy)
        {
            public SessionPortfolioState State { get; } = state;

            public IClientProxy UserProxy { get; set; } = userProxy;

            public (decimal Cash, decimal Equity, decimal RealizedPnL)? LastJournaledSignature { get; set; }
        }

        #endregion
    }

    #endregion
}
