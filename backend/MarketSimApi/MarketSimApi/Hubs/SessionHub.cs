using System.Collections.Concurrent;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Features.Sessions.Join;
using MarketSimApi.Application.Simulation;
using MarketSimApi.Application.Simulation.Determinism;
using MediatR;
using Microsoft.AspNetCore.SignalR;

namespace MarketSimApi.Hubs;

// Live stream for a trading session. Callers join by session id; everyone on the same session
// shares ONE running market (all 12 instruments, broadcast to a SignalR group) rather than each
// connection spinning up its own. The first join starts the market; the last to leave stops it.
//
// The market comes up from the run's SNAPSHOT (seed, sim epoch, speed, budget) resolved when the
// session was started — so a seeded challenge is bit-identical for every player who runs it.
// Speed changes go through the run's speed policy (locked competitions reject them), and a
// tick-budgeted run ends itself and tells the group.
public class SessionHub(ISender sender, INewsEventRepository newsEventRepository) : Hub
{
    #region - - - Fields - - -

    // Wall-clock pacing between frames. How much SIMULATED time each frame covers is the run's
    // (possibly locked) speed level — its "time step".
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(500);

    // The running market for each active session, keyed by session id.
    private static readonly ConcurrentDictionary<Guid, RunningSession> s_RunningSessions = new();

    // Remembers which session each connection joined, so OnDisconnected can clean up.
    private static readonly ConcurrentDictionary<string, Guid> s_SessionIdByConnectionId = new();

    private readonly ISender Sender = sender;
    private readonly INewsEventRepository NewsEventRepository = newsEventRepository;

    #endregion

    #region - - - Methods - - -

    // Join reads top to bottom: resolve the run's configuration, subscribe this connection to its
    // broadcast group, make sure the market is running, and count this connection in.
    public async Task JoinSession(Guid sessionId)
    {
        var _RunConfiguration = await this.ResolveRunConfigurationAsync(sessionId);

        await this.Groups.AddToGroupAsync(Context.ConnectionId, GroupName(sessionId));
        s_SessionIdByConnectionId[Context.ConnectionId] = sessionId;

        var _Session = await this.GetOrStartSessionAsync(sessionId, _RunConfiguration);
        _Session.AddSubscriber();
    }

    // Set the speed dial for the caller's session — rejected when the run's speed policy locked
    // it (competitions have a set time step every competitor must share).
    public Task SetSpeed(int level)
    {
        if (s_SessionIdByConnectionId.TryGetValue(Context.ConnectionId, out var _SessionId)
            && s_RunningSessions.TryGetValue(_SessionId, out var _Session))
        {
            if (!_Session.TrySetSpeed(level))
                throw new HubException("This session's time step is locked by its game type.");
        }

        return Task.CompletedTask;
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (s_SessionIdByConnectionId.TryRemove(Context.ConnectionId, out var _SessionId))
        {
            await this.Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(_SessionId));

            // The last subscriber to leave stops the market and its broadcast loop.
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
    // to be first, both build a market but only the one that wins the dictionary starts its loop;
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
        var _MarketConfig = new SessionMarketConfig(_ScenarioSeed, runConfiguration.SimStartTime, runConfiguration.SpeedLevel);

        var _Market = new SessionMarket(_MarketConfig, _ShockCatalogue);
        var _Subscribers = this.Clients.Group(GroupName(sessionId));

        return new RunningSession(_Market, _Subscribers, runConfiguration.SpeedLocked, runConfiguration.TickBudget);
    }

    private static string GroupName(Guid sessionId) => $"session:{sessionId}";

    #endregion

    #region - - - Nested Types - - -

    // One session's live market plus the background loop that broadcasts it to the group. Created
    // on the first join and shared by every connection on the session; a subscriber count tracks
    // how many are still connected so the loop can stop once the last one leaves. Enforces the
    // run's speed policy and, for budgeted runs, ends the session when its ticks are spent.
    private sealed class RunningSession(SessionMarket market, IClientProxy subscribers, bool speedLocked, int? tickBudget)
    {
        #region - - - Fields - - -

        private readonly SessionMarket Market = market;
        private readonly IClientProxy Subscribers = subscribers;
        private readonly bool SpeedLocked = speedLocked;
        private readonly int? TickBudget = tickBudget;
        private readonly CancellationTokenSource StoppingSource = new();

        private int m_SubscriberCount;

        #endregion

        #region - - - Methods - - -

        // Start the loop that advances the market every tick and pushes each frame to the group,
        // until the session is stopped or its tick budget is spent.
        public void Start() => _ = this.BroadcastUntilStoppedAsync();

        public void AddSubscriber() => Interlocked.Increment(ref this.m_SubscriberCount);

        public int RemoveSubscriber() => Interlocked.Decrement(ref this.m_SubscriberCount);

        // Apply a speed change if this run's policy allows it; false = the time step is locked.
        public bool TrySetSpeed(int level)
        {
            if (this.SpeedLocked)
                return false;

            this.Market.SetSpeed(level);
            return true;
        }

        public void Stop()
        {
            this.StoppingSource.Cancel();
            this.StoppingSource.Dispose();
        }

        private async Task BroadcastUntilStoppedAsync()
        {
            var _StoppingToken = this.StoppingSource.Token;
            try
            {
                // Opening frame: the seeded books, so a client sees the grid before the first trade.
                await this.Subscribers.SendAsync("SessionTick", this.Market.Snapshot(), _StoppingToken);

                var _TicksElapsed = 0;
                while (!_StoppingToken.IsCancellationRequested)
                {
                    await this.Subscribers.SendAsync("SessionTick", this.Market.Step(), _StoppingToken);
                    _TicksElapsed++;

                    // Time limit: a budgeted run ends after exactly TickBudget ticks — the same
                    // market slice for every competitor, regardless of lag or wall-clock.
                    if (this.TickBudget is { } _Budget && _TicksElapsed >= _Budget)
                    {
                        await this.Subscribers.SendAsync("SessionEnded", _TicksElapsed, _StoppingToken);
                        return;
                    }

                    await Task.Delay(TickInterval, _StoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Expected when the last subscriber leaves and the session is stopped.
            }
        }

        #endregion
    }

    #endregion
}
