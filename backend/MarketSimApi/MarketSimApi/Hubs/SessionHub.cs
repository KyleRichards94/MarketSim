using MarketSimApi.Extensions;
using MarketSimApi.Sessions;
using Microsoft.AspNetCore.SignalR;

namespace MarketSimApi.Hubs;

// SignalR transport for a trading session. SessionHost owns the shared market, portfolios,
// and tick/broadcast loops; this hub only joins connections to groups and forwards calls.
public class SessionHub(SessionHost host) : Hub
{
    #region - - - Fields - - -

    private readonly SessionHost Host = host;

    #endregion

    #region - - - Methods - - -

    // Join reads top to bottom: resolve the run's configuration, subscribe this connection to its
    // broadcast group, make sure the market is running, and count this connection in. The first
    // join triggers the warm-up (LoadSessionService fast-tracks the pre-game ticks, with progress
    // broadcast to the group); EVERY joiner then receives the finished SessionWarmup payload
    // before ticks mean anything to it — the client gates its stream on that arrival.
    public async Task JoinSession(Guid sessionId)
    {
        var _CallerUserId = this.ResolveCallerUserId();
        var _RunConfiguration = await this.Host.ResolveRunConfigurationAsync(
            sessionId, _CallerUserId, Context.ConnectionAborted);

        if (_CallerUserId is { } userId
            && !this.Host.TryEnterActiveSession(userId, sessionId, out _))
        {
            throw new HubException(
                "You are already connected to another session. Close it before joining a different one.");
        }

        await this.Groups.AddToGroupAsync(Context.ConnectionId, SessionHost.GroupName(sessionId));
        this.Host.TrackConnection(Context.ConnectionId, sessionId);

        var _Session = await this.Host.GetOrStartSessionAsync(sessionId, _RunConfiguration, Context.ConnectionAborted);
        _Session.AddSubscriber();

        await this.Host.RegisterPortfolioAsync(
            _Session, _CallerUserId, Context.UserIdentifier, Context.ConnectionAborted);

        var _Warmup = await _Session.WarmupCompleted;
        await this.Clients.Caller.SendAsync("SessionWarmup", _Warmup);
    }

    public Task<Guid> PlaceOrder(PlaceOrderRequest request)
        => Task.FromResult(this.Host.PlaceOrder(Context.ConnectionId, Context.UserIdentifier, request));

    public Task CancelOrder(Guid orderId)
    {
        this.Host.CancelOrder(Context.ConnectionId, Context.UserIdentifier, orderId);
        return Task.CompletedTask;
    }

    public Task SetTickRate(int milliseconds)
    {
        this.Host.SetTickRate(Context.ConnectionId, milliseconds);
        return Task.CompletedTask;
    }

    // Resume a PlayerPaced TurnBased freeze after the caller has read the wave cards.
    public Task AcknowledgeWave()
    {
        this.Host.AcknowledgeWave(Context.ConnectionId);
        return Task.CompletedTask;
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (this.Host.OnDisconnected(Context.ConnectionId, this.ResolveCallerUserId(), out var _SessionId))
            await this.Groups.RemoveFromGroupAsync(Context.ConnectionId, SessionHost.GroupName(_SessionId));

        await base.OnDisconnectedAsync(exception);
    }

    private Guid? ResolveCallerUserId()
        => Context.User.TryGetCallerUserId();

    #endregion
}

// The PlaceOrder wire shape. Side/Type ride as strings ("Buy"/"Sell", "Market"/"Limit"/
// "StopLoss"/"TakeProfit") so the client needs no enum mapping; the hub parses and validates
// before anything reaches the engine.
public sealed record PlaceOrderRequest(
    string Symbol,
    string Side,
    string Type,
    int Quantity,
    decimal? LimitPrice,
    decimal? TriggerPrice);
