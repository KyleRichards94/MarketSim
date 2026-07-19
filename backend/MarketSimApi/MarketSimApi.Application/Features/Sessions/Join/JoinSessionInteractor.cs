using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Application.Sessions;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Join;

public sealed class JoinSessionInteractor(ISessionRepository sessionRepository) : IRequestHandler<JoinSessionInputPort, Result<SessionRun>>
{
    #region - - - Fields - - -

    private readonly ISessionRepository SessionRepository = sessionRepository;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<SessionRun>> Handle(JoinSessionInputPort request, CancellationToken cancellationToken)
    {
        var _Session = await this.SessionRepository.GetAsync(request.sessionId, cancellationToken);
        if (_Session == null)
        {
            return Result<SessionRun>.Failure(new Error(ErrorType.Unexpected, "marketsim_session", $"the session with id {request.sessionId} cannot be found."));
        }

        return SessionRun.From(_Session);
    }

    #endregion
}
