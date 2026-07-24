using System.Collections.Concurrent;
using MarketSimApi.Application.Abstractions;

namespace MarketSimApi.Application.Implementations;

public sealed class UserActiveSessionRegistry : IUserActiveSessionRegistry
{
    #region - - - Fields - - -

    private readonly ConcurrentDictionary<Guid, Guid> m_SessionByUserId = new();
    private readonly ConcurrentDictionary<(Guid UserId, Guid SessionId), int> m_RefCounts = new();

    #endregion

    #region - - - Methods - - -

    public Guid? GetActiveSessionId(Guid userId)
        => this.m_SessionByUserId.TryGetValue(userId, out var _SessionId) ? _SessionId : null;

    public bool TryEnter(Guid userId, Guid sessionId, out Guid? conflictingSessionId)
    {
        conflictingSessionId = null;

        if (this.m_SessionByUserId.TryGetValue(userId, out var _CurrentSessionId) && _CurrentSessionId != sessionId)
        {
            conflictingSessionId = _CurrentSessionId;
            return false;
        }

        this.m_SessionByUserId[userId] = sessionId;
        this.m_RefCounts.AddOrUpdate((userId, sessionId), 1, (_, _Count) => _Count + 1);
        return true;
    }

    public void Leave(Guid userId, Guid sessionId)
    {
        var _Key = (userId, sessionId);
        if (!this.m_RefCounts.TryGetValue(_Key, out var _Count))
            return;

        if (_Count <= 1)
        {
            this.m_RefCounts.TryRemove(_Key, out _);
            // Drop the user->session mapping ONLY while it still points at this session — a newer
            // run started in the meantime must survive a late Leave from the abandoned one.
            this.m_SessionByUserId.TryRemove(new KeyValuePair<Guid, Guid>(userId, sessionId));
        }
        else
        {
            this.m_RefCounts[_Key] = _Count - 1;
        }
    }

    public void Clear(Guid userId, Guid sessionId)
    {
        this.m_RefCounts.TryRemove((userId, sessionId), out _);
        this.m_SessionByUserId.TryRemove(new KeyValuePair<Guid, Guid>(userId, sessionId));
    }

    #endregion
}
