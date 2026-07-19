using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Application.Sessions;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Join;

public sealed class JoinSessionInteractor(
    ISessionRepository sessionRepository,
    IUserActiveSessionRegistry activeSessions) : IRequestHandler<JoinSessionInputPort, Result<SessionRun>>
{
    #region - - - Fields - - -

    private readonly ISessionRepository SessionRepository = sessionRepository;
    private readonly IUserActiveSessionRegistry ActiveSessions = activeSessions;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<SessionRun>> Handle(JoinSessionInputPort request, CancellationToken cancellationToken)
    {
        if (request.UserId is { } userId)
        {
            var _Blocked = UserActiveSessionPolicy.BlockIfInAnotherSession(
                this.ActiveSessions, userId, permittedSessionId: request.SessionId);
            if (_Blocked is not null)
                return Result<SessionRun>.Failure(_Blocked);
        }

        var _Session = await this.SessionRepository.GetAsync(request.SessionId, cancellationToken);
        if (_Session == null)
        {
            return Result<SessionRun>.Failure(new Error(ErrorType.Unexpected, "marketsim_session", $"the session with id {request.SessionId} cannot be found."));
        }

        if (_Session.EndedAt is not null)
        {
            return Result<SessionRun>.Failure(Error.Conflict("session.ended", "This session has ended — its result is final. Start a new run from the lobby."));
        }

        return SessionRun.From(_Session);
    }

    #endregion
}
