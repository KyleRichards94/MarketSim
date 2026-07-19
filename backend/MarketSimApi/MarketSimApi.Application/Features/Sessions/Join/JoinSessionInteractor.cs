using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Application.Sessions;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Join;

public sealed class JoinSessionInteractor(
    ISessionRepository sessionRepository,
    IUserRepository users,
    IUserActiveSessionRegistry activeSessions) : IRequestHandler<JoinSessionInputPort, Result<SessionRun>>
{
    #region - - - Fields - - -

    private readonly ISessionRepository SessionRepository = sessionRepository;
    private readonly IUserRepository Users = users;
    private readonly IUserActiveSessionRegistry ActiveSessions = activeSessions;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<SessionRun>> Handle(JoinSessionInputPort request, CancellationToken cancellationToken)
    {
        var _UserId = await AuthenticatedUserResolver.ResolveUserIdAsync(this.Users, request.UserName, cancellationToken);
        if (_UserId is { } userId)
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

        return SessionRun.From(_Session);
    }

    #endregion
}
