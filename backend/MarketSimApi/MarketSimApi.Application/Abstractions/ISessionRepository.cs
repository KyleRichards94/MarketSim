using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Abstractions;

public interface ISessionRepository
{
    Task CreateAsync(TradingSession session, CancellationToken ct);
    Task<TradingSession?> GetAsync(Guid sessionId, CancellationToken ct);
}
