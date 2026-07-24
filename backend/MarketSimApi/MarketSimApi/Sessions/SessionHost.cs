using System.Collections.Concurrent;
using System.Text.Json;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Features.Sessions.Definitions;
using MarketSimApi.Application.Features.Sessions.Join;
using MarketSimApi.Application.Sessions;
using MarketSimApi.Application.Simulation;
using MarketSimApi.Application.Simulation.Determinism;
using MarketSimApi.Application.Simulation.Loading;
using MarketSimApi.Application.Simulation.Portfolios;
using MarketSimApi.Application.Simulation.Trading;
using MarketSimApi.Domain.Entities;
using MarketSimApi.Hubs;
using MediatR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace MarketSimApi.Sessions;

// Owns the live markets behind SessionHub. Callers join by session id; everyone on the same
// session shares ONE running market (all 12 instruments, broadcast to a SignalR group) rather
// than each connection spinning up its own. The first join starts the market; the last to
// leave stops it.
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
// and changed frames are journaled as tick-stamped PortfolioSnapshot rows.
// ORDERS — authenticated joiners trade IN the market: PlaceOrder queues an order that enters
// its instrument's shared book inside the next engine tick (players and bots are the same
// liquidity pool — player orders consume depth, rest, and move price). Lifecycle updates
// stream back to the owner as "OrderUpdate" and every state lands in the PlayerOrders log.
// Singleton: owns process-wide running markets. Scoped repos / MediatR are resolved per
// operation via IServiceScopeFactory (same pattern as PortfolioSnapshotWriter) so we never
// captive-depend on a request DbContext.
public sealed class SessionHost(
    IServiceScopeFactory scopeFactory,
    IPortfolioSnapshotWriter snapshotWriter,
    IPlayerOrderWriter playerOrderWriter,
    IUserActiveSessionRegistry activeSessions,
    ISessionFinalizer sessionFinalizer,
    IHubContext<SessionHub> hubContext) : ISessionTerminator
{
    #region - - - Fields - - -

    // Fastest the host will ever push frames to clients regardless of how fast the sim is ticking.
    private const int MinBroadcastIntervalMs = 100;

    // Egress cap: a coalesced frame carries at most this many orders/trades per instrument
    // (most recent kept) so a fast tick rate cannot produce unbounded frame sizes.
    private const int MaxActivityRowsPerInstrument = 300;

    // Order-size sanity clamp — generous for the current bankroll, tight enough to stop a
    // typo'd quantity from swallowing a whole book side.
    private const int MaxOrderQuantity = 100_000;

    // The running market for each active session, keyed by session id.
    private static readonly ConcurrentDictionary<Guid, RunningSession> s_RunningSessions = new();

    // Remembers which session each connection joined, so OnDisconnected can clean up.
    private static readonly ConcurrentDictionary<string, Guid> s_SessionIdByConnectionId = new();

    private readonly IServiceScopeFactory ScopeFactory = scopeFactory;
    private readonly IPortfolioSnapshotWriter SnapshotWriter = snapshotWriter;
    private readonly IPlayerOrderWriter PlayerOrderWriter = playerOrderWriter;
    private readonly IUserActiveSessionRegistry ActiveSessions = activeSessions;
    private readonly IHubContext<SessionHub> HubContext = hubContext;

    #endregion

    #region - - - Methods - - -

    public static string GroupName(Guid sessionId) => $"session:{sessionId}";

    // Validates the session exists and returns the configuration snapshotted onto its run row.
    public async Task<SessionRun> ResolveRunConfigurationAsync(Guid sessionId, Guid? callerUserId, CancellationToken cancellationToken)
    {
        using var _Scope = this.ScopeFactory.CreateScope();
        var _Sender = _Scope.ServiceProvider.GetRequiredService<ISender>();
        var _JoinResult = await _Sender.Send(new JoinSessionInputPort(sessionId, callerUserId), cancellationToken);
        if (_JoinResult.IsFailure)
            throw new HubException(_JoinResult.Error!.Message);

        return _JoinResult.Value;
    }

    public bool TryEnterActiveSession(Guid userId, Guid sessionId, out Guid? conflictingSessionId)
        => this.ActiveSessions.TryEnter(userId, sessionId, out conflictingSessionId);

    // Supersede a user's current run when they start a new one (single-player: one live run each).
    // Stops the market — its teardown writes the terminal marker + final scores (idempotent, so a
    // race with a natural budget-complete ending is harmless) — and releases the active-session
    // claim so the fresh run can take the slot. Any still-open connection to the old session is
    // left orphaned; its later disconnect is a no-op (the market is already gone, the claim cleared).
    // [STUB: multiplayer] Lobbies will not tear a shared session down just because one player leaves.
    public async Task TerminateUserSessionAsync(Guid userId, CancellationToken ct)
    {
        var _SessionId = this.ActiveSessions.GetActiveSessionId(userId);
        if (_SessionId is null)
            return;

        // If the market is live, stopping it finalizes the run (EndedAt + final scores) in its
        // teardown. If it is not running — already stopped on disconnect, or started but never
        // joined — mark the row ended directly so a superseded run can never linger "live". Both
        // paths go through the finalizer, which is idempotent once EndedAt is set.
        if (s_RunningSessions.TryRemove(_SessionId.Value, out var _Session))
            _Session.Stop();
        else
            await sessionFinalizer.FinalizeAsync(_SessionId.Value, finalTickIndex: 0, [], ct);

        this.ActiveSessions.Clear(userId, _SessionId.Value);
    }

    public void TrackConnection(string connectionId, Guid sessionId)
        => s_SessionIdByConnectionId[connectionId] = sessionId;

    // Return the session's running market, starting it on the first join.
    // to be first, both build a market but only the one that wins the dictionary starts its loops;
    // the other is discarded unused.
    internal async Task<RunningSession> GetOrStartSessionAsync(Guid sessionId, SessionRun run, CancellationToken cancellationToken)
    {
        if (s_RunningSessions.TryGetValue(sessionId, out var _AlreadyRunning))
            return _AlreadyRunning;

        var _NewSession = await this.BuildSessionAsync(run, cancellationToken);
        var _Session = s_RunningSessions.GetOrAdd(sessionId, _NewSession);

        if (ReferenceEquals(_Session, _NewSession))
            _Session.Start();

        return _Session;
    }

    // Attach the caller's portfolio to the running session. Anonymous connections spectate —
    // no account, no PortfolioUpdate stream. A first join opens the DB row (flat starting cash
    // for fairness); a rejoin re-attaches to the live state already in the session, so open
    // positions survive a reconnect. A token naming a deleted user quietly spectates too.
    internal async Task RegisterPortfolioAsync(
        RunningSession session,
        Guid? userId,
        string? userKey,
        CancellationToken cancellationToken)
    {
        if (userId is not { } resolvedUserId)
            return;

        if (string.IsNullOrEmpty(userKey))
            return;

        using var _Scope = this.ScopeFactory.CreateScope();
        var _Users = _Scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var _Portfolios = _Scope.ServiceProvider.GetRequiredService<ISessionPortfolioRepository>();
        var _Orders = _Scope.ServiceProvider.GetRequiredService<IPlayerOrderRepository>();

        var _User = await _Users.FindByIDAsync(resolvedUserId, cancellationToken);
        if (_User is null)
            return;

        var _Policy = session.Config.PlayerPolicy;
        var _PortfolioRow = await _Portfolios.GetOrCreateAsync(
            session.Config.SessionID, _User.ID, _Policy.StartingCash, cancellationToken);

        // Seed the trade-cap counter from the order log so a server restart (fresh live state
        // over an existing row) cannot hand the cap back. A rejoin into live state ignores the
        // fresh object — the in-memory counter it already carries stays authoritative.
        var _CompletedTrades = await _Orders.CountCompletedTradesAsync(
            _PortfolioRow.ID, cancellationToken);

        session.RegisterPortfolio(
            userKey,
            new SessionPortfolioState(_PortfolioRow.ID, _User.ID, _Policy, _PortfolioRow.Cash, _PortfolioRow.RealizedPnL, _CompletedTrades),
            this.HubContext.Clients.User(userKey));
    }

    // Place an order into the caller's session. Validation that needs no market state happens
    // HERE and fails fast as a HubException; the order id returns immediately and the outcome
    // (accepted/filled/rejected by the engine) arrives on the "OrderUpdate" stream once the
    // next tick processes it.
    public Guid PlaceOrder(string connectionId, string? userKey, PlaceOrderRequest request)
    {
        var (_Session, _UserId) = this.ResolveTradingCaller(connectionId, userKey);

        if (string.IsNullOrWhiteSpace(request.Symbol) || !_Session.HasInstrument(request.Symbol))
            throw new HubException($"Unknown symbol '{request.Symbol}' for this session.");
        if (!Enum.TryParse<PlayerOrderSide>(request.Side, ignoreCase: true, out var _Side))
            throw new HubException("Order side must be Buy or Sell.");
        if (!Enum.TryParse<PlayerOrderType>(request.Type, ignoreCase: true, out var _Type))
            throw new HubException("Order type must be Market, Limit, StopLoss or TakeProfit.");
        if (request.Quantity is < 1 or > MaxOrderQuantity)
            throw new HubException($"Quantity must be between 1 and {MaxOrderQuantity:N0}.");
        if (_Type == PlayerOrderType.Limit && request.LimitPrice is not > 0m)
            throw new HubException("Limit orders need a positive limit price.");
        if (_Type is PlayerOrderType.StopLoss or PlayerOrderType.TakeProfit)
        {
            if (request.TriggerPrice is not > 0m)
                throw new HubException("Stop-loss and take-profit orders need a positive trigger price.");
            if (_Side != PlayerOrderSide.Sell)
                throw new HubException("Stop-loss and take-profit orders sell an existing position — side must be Sell.");
        }

        return _Session.PlacePlayerOrder(
            _UserId,
            request.Symbol,
            _Side,
            _Type,
            request.Quantity,
            _Type == PlayerOrderType.Limit ? request.LimitPrice : null,
            _Type is PlayerOrderType.StopLoss or PlayerOrderType.TakeProfit ? request.TriggerPrice : null);
    }

    // Cancel one of the caller's live orders. Ownership is enforced engine-side; cancelling
    // an unknown or already-terminal order is a silent no-op.
    public void CancelOrder(string connectionId, string? userKey, Guid orderId)
    {
        var (_Session, _UserId) = this.ResolveTradingCaller(connectionId, userKey);
        _Session.CancelPlayerOrder(orderId, _UserId);
    }

    // Set the wall-clock pacing for the caller's session — rejected when the run's tick-rate
    // policy locked it (competitions share one decision cadence), clamped to server bounds
    // otherwise. Never affects the market path, only how fast it plays.
    public void SetTickRate(string connectionId, int milliseconds)
    {
        if (s_SessionIdByConnectionId.TryGetValue(connectionId, out var _SessionId)
            && s_RunningSessions.TryGetValue(_SessionId, out var _Session))
        {
            var _Clamped = Math.Clamp(
                milliseconds,
                SessionDefinitionRules.MinTickRateMs,
                SessionDefinitionRules.MaxTickRateMs);

            if (!_Session.TrySetTickRate(_Clamped))
                throw new HubException("This session's tick rate is locked by its game type.");
        }
    }

    // End a PlayerPaced TurnBased action window. Only meaningful while the sim is frozen on a wave.
    public void AcknowledgeWave(string connectionId)
    {
        if (s_SessionIdByConnectionId.TryGetValue(connectionId, out var _SessionId)
            && s_RunningSessions.TryGetValue(_SessionId, out var _Session))
        {
            _Session.AcknowledgeWave();
        }
    }

    // Connection left: drop the active-session claim, and stop the market when this was the
    // last subscriber. Returns true when the connection had joined a session (hub removes the group).
    public bool OnDisconnected(string connectionId, Guid? userId, out Guid sessionId)
    {
        if (!s_SessionIdByConnectionId.TryRemove(connectionId, out sessionId))
            return false;

        if (userId is { } resolvedUserId)
            this.ActiveSessions.Leave(resolvedUserId, sessionId);

        // The last subscriber to leave stops the market and its loops.
        if (s_RunningSessions.TryGetValue(sessionId, out var _Session) && _Session.RemoveSubscriber() == 0)
        {
            s_RunningSessions.TryRemove(sessionId, out _);
            _Session.Stop();
        }

        return true;
    }

    // Trading calls need what watching doesn't: a joined running session AND an identity with
    // a registered portfolio behind it. Spectators fail here, with a message saying why.
    private (RunningSession Session, Guid UserId) ResolveTradingCaller(string connectionId, string? userKey)
    {
        if (!s_SessionIdByConnectionId.TryGetValue(connectionId, out var _SessionId)
            || !s_RunningSessions.TryGetValue(_SessionId, out var _Session))
            throw new HubException("Join a session before trading.");

        if (string.IsNullOrEmpty(userKey) || !_Session.TryResolveUser(userKey, out var _UserId))
            throw new HubException("Sign in to trade — spectators can watch but not place orders.");

        return (_Session, _UserId);
    }

    // Build the market for a run from its snapshot. The shock catalogue is read from the DB here
    // — on the server, at session start, in stable ID order — and fingerprinted into the seed, so
    // the same published seed against an edited catalogue is detectably a different scenario.
    // The client never fetches news events at runtime; shocks arrive only on the stream.
    private async Task<RunningSession> BuildSessionAsync(SessionRun run, CancellationToken cancellationToken)
    {
        using var _Scope = this.ScopeFactory.CreateScope();
        var _NewsEvents = await _Scope.ServiceProvider
            .GetRequiredService<INewsEventRepository>()
            .AllAsync(cancellationToken);

        var _ShockCatalogue = _NewsEvents.Select(ShockTemplate.FromEntity).ToList();
        var _CatalogueHash = ShockCatalogueHasher.Hash(_ShockCatalogue);
        var _MarketConfig = run.ToMarketConfig(_CatalogueHash);

        var _Market = new SessionMarket(_MarketConfig, _ShockCatalogue);
        var _Subscribers = this.HubContext.Clients.Group(GroupName(run.SessionID));

        return new RunningSession(
            run,
            _Market,
            _Subscribers,
            this.SnapshotWriter,
            this.PlayerOrderWriter,
            sessionFinalizer,
            Math.Clamp(run.TickRateMs, SessionDefinitionRules.MinTickRateMs, SessionDefinitionRules.MaxTickRateMs));
    }

    #endregion

    #region - - - Nested Types - - -

    // One session's live market plus the background work that runs it: the WARM-UP (fast-tracks
    // the pre-game ticks before anything streams), then the SIM loop (advances one tick per
    // TickRateMs) and the BROADCAST loop (ships coalesced frames at a bounded rate). Created on
    // the first join and shared by every connection on the session; a subscriber count tracks
    // how many are still connected so the loops can stop once the last one leaves.
    internal sealed class RunningSession(SessionRun config, SessionMarket market, IClientProxy subscribers, IPortfolioSnapshotWriter snapshotWriter, IPlayerOrderWriter orderWriter, ISessionFinalizer finalizer, int clampedInitialTickRateMs)
    {
        #region - - - Fields - - -

        // Journal pacing: a batch is written once it holds this many rows, or when anything has
        // waited this long — so replays lag live play by seconds at most without a DB round
        // trip per frame.
        private const int SnapshotFlushBatchSize = 25;
        private static readonly TimeSpan SnapshotFlushInterval = TimeSpan.FromSeconds(5);

        // Snapshot JSON follows the wire casing so replay payloads parse like live ones.
        private static readonly JsonSerializerOptions s_SnapshotJsonOptions = new(JsonSerializerDefaults.Web);

        public SessionRun Config { get; } = config;

        private readonly SessionMarket Market = market;
        private readonly IClientProxy Subscribers = subscribers;
        private readonly IPortfolioSnapshotWriter SnapshotWriter = snapshotWriter;
        private readonly IPlayerOrderWriter OrderWriter = orderWriter;
        private readonly ISessionFinalizer Finalizer = finalizer;

        // The newest shipped frame — what the run's final valuations are marked against.
        private SessionTick? m_LastFrame;
        private readonly CancellationTokenSource StoppingSource = new();

        // The live accounts playing this session, keyed by user id. Registered on join, kept
        // across reconnects, valued after every shipped frame. The user-key map turns the
        // hub's connection identity (username) back into the user id trading calls need.
        private readonly ConcurrentDictionary<Guid, RegisteredPortfolio> PortfoliosByUserId = new();
        private readonly ConcurrentDictionary<string, Guid> UserIdByUserKey = new();

        // Player-order lifecycle events drained from the market by the SIM loop, shipped and
        // persisted by the BROADCAST loop (same handoff pattern as the pending ticks).
        private readonly object m_OrderEventsLock = new();
        private readonly List<PlayerOrderEvent> m_PendingOrderEvents = new();

        // The sim loop's task, so teardown can wait for stepping to truly stop before it
        // sweeps the books for leftover working orders.
        private Task? m_SimLoopTask;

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

        private volatile int m_TickRateMs = clampedInitialTickRateMs;
        private volatile bool m_SimFinished;
        private int m_SubscriberCount;

        // TurnBased pause gate — replaced at each wave so AcknowledgeWave can resume PlayerPaced.
        private TaskCompletionSource m_WaveResume =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int m_WaveFrozen;

        #endregion

        #region - - - Methods - - -

        public Task<SessionWarmupView> WarmupCompleted => this.WarmupSource.Task;

        public void Start() => _ = this.RunSessionAsync();

        // Only resumes while a wave window is actually open — late/spurious acks are ignored.
        public void AcknowledgeWave()
        {
            if (Interlocked.CompareExchange(ref this.m_WaveFrozen, 0, 1) == 1)
                this.m_WaveResume.TrySetResult();
        }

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
                    this.Config.SimSpanPerTickSeconds,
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

            this.m_SimLoopTask = this.RunSimLoopAsync();
            _ = this.RunBroadcastLoopAsync(_OpeningFrame, _OpeningTickIndex);
        }

        public void AddSubscriber() => Interlocked.Increment(ref this.m_SubscriberCount);

        public int RemoveSubscriber() => Interlocked.Decrement(ref this.m_SubscriberCount);

        // Attach a user's account to this running session. First join creates the live state;
        // a rejoin keeps the existing state (open positions must survive a reconnect) and only
        // re-points the delivery proxy at the user's current connections.
        public void RegisterPortfolio(string userKey, SessionPortfolioState freshState, IClientProxy userProxy)
        {
            this.UserIdByUserKey[userKey] = freshState.UserID;
            this.PortfoliosByUserId.AddOrUpdate(
                freshState.UserID,
                _ => new RegisteredPortfolio(freshState, userProxy),
                (_, _Existing) =>
                {
                    _Existing.UserProxy = userProxy;
                    return _Existing;
                });
        }

        public bool TryResolveUser(string userKey, out Guid userId)
            => this.UserIdByUserKey.TryGetValue(userKey, out userId);

        public bool HasInstrument(string symbol) => this.Market.HasInstrument(symbol);

        // Hand a validated order to the market. It enters its instrument's shared book inside
        // the next Step(); every lifecycle change comes back through the order-event pump.
        public Guid PlacePlayerOrder(Guid userId, string symbol, PlayerOrderSide side, PlayerOrderType type, int quantity, decimal? limitPrice, decimal? triggerPrice)
        {
            this.PortfoliosByUserId.TryGetValue(userId, out var _Registered);
            if (_Registered is null)
                throw new HubException("No portfolio is registered for this session — rejoin the session stream.");

            // AGB-16: the run's trade cap — BUYS ONLY, so a capped player can always exit
            // positions (sells, stops and take-profits never count and are never blocked).
            // Enforced at placement only — orders already working were placed under the cap
            // and complete normally (their escrow is committed).
            if (side == PlayerOrderSide.Buy && !_Registered.State.HasTradeCapacity)
                throw new HubException($"Trade limit reached — this game type allows {_Registered.State.MaxTradesPerRun:N0} buys per run. Sells are always allowed.");

            var _Ticket = new PlayerOrderTicket(userId, _Registered.State, symbol, side, type, quantity, limitPrice, triggerPrice);
            this.Market.SubmitPlayerOrder(_Ticket);
            return _Ticket.ID;
        }

        public void CancelPlayerOrder(Guid orderId, Guid userId)
            => this.Market.CancelPlayerOrder(orderId, userId);

        // Apply a pacing change if this run's policy allows it; false = the tick rate is locked.
        public bool TrySetTickRate(int clampedMilliseconds)
        {
            if (this.Config.TickRateLocked)
                return false;

            this.m_TickRateMs = clampedMilliseconds;
            return true;
        }

        public void Stop()
        {
            this.StoppingSource.Cancel();

            // Detached on purpose — the final journal writes must outlive the cancel.
            _ = this.FinalizeAsync();
        }

        // The teardown tail: wait for the sim loop to actually stop stepping (the books are
        // single-threaded), sweep leftover working orders into Cancelled rows, write the last
        // order/snapshot batches down, and END THE RUN FOR GOOD — persist the terminal marker and
        // each account's final score. This is how an abandoned run (last subscriber left before the
        // budget was spent) still gets an EndedAt, so it can never be resurrected or linger "live".
        // Idempotent with the natural budget-complete ending (the finalizer no-ops once EndedAt is
        // set). No sends here — the subscribers are gone.
        private async Task FinalizeAsync()
        {
            try
            {
                if (this.m_SimLoopTask is { } _SimLoop)
                    await _SimLoop;

                var _Leftovers = this.Market.CancelAllPlayerOrders("Session ended.");
                if (_Leftovers.Count > 0)
                {
                    lock (this.m_OrderEventsLock)
                        this.m_PendingOrderEvents.AddRange(_Leftovers);
                }

                await this.PublishOrderEventsAsync(sendToOwners: false, CancellationToken.None);
                await this.FlushSnapshotsAsync(force: true, CancellationToken.None);

                await this.Finalizer.FinalizeAsync(
                    this.Config.SessionID, this.m_LatestTickIndex, this.BuildFinalViews(), CancellationToken.None);
            }
            catch
            {
                // Teardown is fire-and-forget; a failed final write must not become an
                // unobserved task exception.
            }
            finally
            {
                this.StoppingSource.Dispose();
            }
        }

        // Value every registered account against the last shipped frame — the run's terminal result.
        // Empty when nothing ever streamed (no frame to mark against).
        private IReadOnlyList<(Guid UserId, PortfolioView Final)> BuildFinalViews()
        {
            var _FinalFrame = this.m_LastFrame;
            return _FinalFrame is null
                ? []
                : this.PortfoliosByUserId
                    .Select(entry => (entry.Key, entry.Value.State.MarkToMarket(_FinalFrame, this.m_LatestTickIndex)))
                    .ToList();
        }

        // THE SIM LOOP: advances the market one tick per TickRateMs of wall time, queueing every
        // tick for the broadcaster. Ends when the tick budget is spent or the session stops.
        // TurnBased: after a wave-boundary tick, freeze until acknowledge / timed window — pacing
        // only; tick indices do not advance while held.
        private async Task RunSimLoopAsync()
        {
            var _StoppingToken = this.StoppingSource.Token;
            try
            {
                var _TicksElapsed = 0;
                while (!_StoppingToken.IsCancellationRequested)
                {
                    var _Tick = this.Market.Step();
                    var _Wave = this.Market.ConsumeLastWave();
                    lock (this.m_PendingLock)
                    {
                        this.m_PendingTicks.Add(_Tick);
                        this.m_LatestTickIndex = this.Market.TickIndex;
                    }

                    // Player orders were processed inside Step, in the same books as the
                    // bots; hand their lifecycle events to the broadcast loop.
                    var _PlayerEvents = this.Market.DrainPlayerOrderEvents();
                    if (_PlayerEvents.Count > 0)
                    {
                        // Count each BUY against the trade cap the moment it completes as a
                        // trade (terminal Filled/PartiallyFilled; each order emits that once).
                        // Sells are exits — they never spend the budget.
                        foreach (var _Event in _PlayerEvents)
                        {
                            if (_Event.Ticket.Side == PlayerOrderSide.Buy
                                && _Event.Ticket.Status is PlayerOrderStatus.Filled or PlayerOrderStatus.PartiallyFilled)
                                _Event.Ticket.Portfolio.RecordCompletedTrade();
                        }

                        lock (this.m_OrderEventsLock)
                            this.m_PendingOrderEvents.AddRange(_PlayerEvents);
                    }

                    _TicksElapsed++;
                    if (this.Config.TickBudget is { } _Budget && _TicksElapsed >= _Budget)
                        break;

                    if (_Wave is not null)
                        await this.AwaitWaveActionWindowAsync(_Wave, _StoppingToken);
                    else
                        await Task.Delay(this.m_TickRateMs, _StoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Expected when the last subscriber leaves — including mid-wave freeze.
            }
            finally
            {
                this.m_SimFinished = true;
                Interlocked.Exchange(ref this.m_WaveFrozen, 0);
                this.m_WaveResume.TrySetResult();
            }
        }

        // Ship the wave ceremony, then hold the sim loop (not the tick index) until the window ends.
        private async Task AwaitWaveActionWindowAsync(NewsWaveBatch wave, CancellationToken stoppingToken)
        {
            var _WindowMode = this.Config.ActionWindowMode ?? ActionWindowMode.PlayerPaced;
            int? _TotalTurns = this.Config.TickBudget is { } budget && this.Config.TicksPerTurn is { } tpt and > 0
                ? budget / tpt
                : null;

            await this.Subscribers.SendAsync(
                "NewsWave",
                new NewsWaveEvent(
                    wave.TurnIndex,
                    _TotalTurns,
                    _WindowMode.ToString(),
                    this.Config.ActionWindowSeconds,
                    wave.Stories),
                stoppingToken);

            this.m_WaveResume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Interlocked.Exchange(ref this.m_WaveFrozen, 1);

            try
            {
                if (_WindowMode == ActionWindowMode.Timed
                    && this.Config.ActionWindowSeconds is { } seconds and > 0)
                {
                    using var _Linked = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                    var _Delay = Task.Delay(TimeSpan.FromSeconds(seconds), _Linked.Token);
                    var _Ack = this.m_WaveResume.Task;
                    var _Winner = await Task.WhenAny(_Delay, _Ack);
                    if (_Winner == _Ack)
                        await _Linked.CancelAsync();
                    else
                        await _Delay;
                    return;
                }

                // PlayerPaced: wait for AcknowledgeWave, or session teardown cancellation.
                await this.m_WaveResume.Task.WaitAsync(stoppingToken);
            }
            finally
            {
                Interlocked.Exchange(ref this.m_WaveFrozen, 0);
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

                    await this.PublishOrderEventsAsync(sendToOwners: true, _StoppingToken);
                    await this.FlushSnapshotsAsync(force: false, _StoppingToken);

                    // A budgeted run ends once the sim is done and every tick has been shipped.
                    if (this.m_SimFinished && _TicksToShip.Count == 0)
                    {
                        // The sim loop has stopped stepping, so the books are safe to sweep:
                        // cancel leftover working orders and ship/journal those cancellations.
                        var _Leftovers = this.Market.CancelAllPlayerOrders("Session ended.");
                        if (_Leftovers.Count > 0)
                        {
                            lock (this.m_OrderEventsLock)
                                this.m_PendingOrderEvents.AddRange(_Leftovers);
                        }

                        await this.PublishOrderEventsAsync(sendToOwners: true, _StoppingToken);
                        await this.FlushSnapshotsAsync(force: true, _StoppingToken);

                        // The run is over: persist the terminal marker and each account's
                        // final valuation (CancellationToken.None — the ending must land
                        // even if the last subscriber is already leaving).
                        await this.Finalizer.FinalizeAsync(
                            this.Config.SessionID, this.m_LatestTickIndex, this.BuildFinalViews(), CancellationToken.None);

                        await this.Subscribers.SendAsync("SessionEnded", this.Config.TickBudget ?? 0, _StoppingToken);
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

        // Ship this cycle's order-lifecycle events to their owners and journal them: one
        // "OrderUpdate" per event to the owning user, then one upsert batch where the LAST
        // state per order (and the last balance per portfolio) wins — the write-through that
        // keeps the persisted spine in step with fills.
        private async Task PublishOrderEventsAsync(bool sendToOwners, CancellationToken ct)
        {
            List<PlayerOrderEvent> _Events;
            lock (this.m_OrderEventsLock)
            {
                if (this.m_PendingOrderEvents.Count == 0)
                    return;

                _Events = new List<PlayerOrderEvent>(this.m_PendingOrderEvents);
                this.m_PendingOrderEvents.Clear();
            }

            if (sendToOwners)
            {
                foreach (var _Event in _Events)
                {
                    if (this.PortfoliosByUserId.TryGetValue(_Event.Ticket.UserID, out var _Registered))
                        await _Registered.UserProxy.SendAsync("OrderUpdate", _Event.View, ct);
                }
            }

            var _RowsByOrderId = new Dictionary<Guid, PlayerOrder>();
            var _BalancesByPortfolioId = new Dictionary<Guid, PortfolioBalance>();
            foreach (var _Event in _Events)
            {
                _RowsByOrderId[_Event.Ticket.ID] = _Event.Ticket.ToRow(this.Config.SessionID);
                if (_Event.Balance is { } _Balance)
                    _BalancesByPortfolioId[_Balance.PortfolioID] = _Balance;
            }

            await this.OrderWriter.WriteAsync(
                _RowsByOrderId.Values.ToList(),
                _BalancesByPortfolioId.Values.ToList(),
                ct);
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
        {
            this.m_LastFrame = tick;
            return this.Subscribers.SendAsync(
                "SessionTick",
                new SessionFrame(tick.SimTime, this.m_TickRateMs, ticksCovered, tick.Instruments),
                ct);
        }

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
