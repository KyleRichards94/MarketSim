using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace MarketSimApi.Hubs;

// Simplest possible live stream: caller joins a session, then receives a random
// number every second on the "PriceTick" event until they disconnect.
public class SessionHub : Hub
{
    #region - - - Fields - - -

    private static readonly ConcurrentDictionary<string, CancellationTokenSource> s_StreamsByConnectionId = new();

    #endregion

    #region - - - Methods - - -

    public Task JoinSession(Guid sessionId)
    {
        var _Cts = new CancellationTokenSource();
        s_StreamsByConnectionId[Context.ConnectionId] = _Cts;

        _ = StreamTicksAsync(Clients.Caller, _Cts.Token);

        return Task.CompletedTask;
    }

    private static async Task StreamTicksAsync(ISingleClientProxy caller, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await caller.SendAsync("PriceTick", Random.Shared.Next(1, 1000), ct);
                await Task.Delay(TimeSpan.FromSeconds(0.03), ct);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when the connection closes or JoinSession's stream is cancelled.
        }
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (s_StreamsByConnectionId.TryRemove(Context.ConnectionId, out var _Cts))
            _Cts.Cancel();

        return base.OnDisconnectedAsync(exception);
    }

    #endregion
}
