using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Join;

public sealed class JoinSessionInteractor(ISessionRepository sessionRepository) : IRequestHandler<JoinSessionInputPort, Result<JoinSessionResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionRepository SessionRepository = sessionRepository;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<JoinSessionResponse>> Handle(JoinSessionInputPort request, CancellationToken cancellationToken)
    {
        var _Session = await this.SessionRepository.GetAsync(request.sessionId, cancellationToken);
        if (_Session == null)
        {
            return Result<JoinSessionResponse>.Failure(new Error(ErrorType.Unexpected, "marketsim_session", $"the session with id {request.sessionId} cannot be found."));
        }

        // Rows created before the definition system have no seed/time-model — treat them as
        // ad-hoc free play with stable fallbacks (deterministic for that session).
        var _ResolvedSeed = _Session.Seed ?? BitConverter.ToInt64(_Session.ID.ToByteArray(), 0);

        return new JoinSessionResponse(
            _Session.ID,
            _Session.StartedAt,
            _ResolvedSeed,
            _Session.SimStartTime == default ? _Session.StartedAt : _Session.SimStartTime,
            _Session.SimSpanPerTickSeconds > 0 ? _Session.SimSpanPerTickSeconds : 1.0,
            _Session.TickRateMs > 0 ? _Session.TickRateMs : 500,
            _Session.TickRateLocked,
            _Session.TickBudget,
            _Session.UniverseSymbolsJson,
            _Session.NewsMode,
            _Session.NewsSpawnIntervalTicks);
    }

    #endregion
}
