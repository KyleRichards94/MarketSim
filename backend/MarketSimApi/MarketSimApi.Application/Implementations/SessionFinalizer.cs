using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Simulation.Portfolios;
using MarketSimApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MarketSimApi.Application.Implementations;

// Singleton, own scope per call (the broadcast loop outlives any request scope).
public sealed class SessionFinalizer(IServiceScopeFactory scopeFactory) : ISessionFinalizer
{
    #region - - - Fields - - -

    private readonly IServiceScopeFactory ScopeFactory = scopeFactory;

    #endregion

    #region - - - Methods - - -

    public async Task FinalizeAsync(
        Guid sessionId,
        long finalTickIndex,
        IReadOnlyList<(Guid UserId, PortfolioView Final)> finalViews,
        CancellationToken ct)
    {
        using var _Scope = this.ScopeFactory.CreateScope();
        var _DbContext = _Scope.ServiceProvider.GetRequiredService<IMarketSimDbContext>();

        var _Session = await _DbContext.TradingSessions.FirstOrDefaultAsync(s => s.ID == sessionId, ct);
        if (_Session is null || _Session.EndedAt is not null)
            return;

        _Session.EndedAt = DateTime.UtcNow;
        _Session.FinalTickIndex = finalTickIndex;

        // Scores exist only for published game-types — a pinned digest is the board's key.
        var _Digest = _Session.DefinitionID is { } definitionId
            ? (await _DbContext.SessionDefinitions.FirstOrDefaultAsync(d => d.ID == definitionId, ct))?.BaselineDigest
            : null;

        if (_Digest is not null)
        {
            foreach (var (_UserId, _Final) in finalViews)
                _DbContext.ChallengeRuns.Add(new ChallengeRun
                {
                    ID = Guid.NewGuid(),
                    SessionID = sessionId,
                    DefinitionID = _Session.DefinitionID!.Value,
                    UserID = _UserId,
                    PortfolioID = _Final.PortfolioID,
                    BaselineDigest = _Digest,
                    StartingCash = _Final.StartingCash,
                    FinalEquity = _Final.Equity,
                    RealizedPnL = _Final.RealizedPnL,
                    TradesUsed = _Final.TradesUsed,
                    FinalTickIndex = finalTickIndex,
                    CompletedAtUtc = _Session.EndedAt.Value,
                });
        }

        await _DbContext.SaveChangesAsync(ct);
    }

    #endregion
}
