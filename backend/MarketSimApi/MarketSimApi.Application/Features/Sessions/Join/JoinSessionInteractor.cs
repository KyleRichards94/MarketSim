using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Join;

public sealed class JoinSessionInteractor(ISessionRepository sessionRepository, IDateTime dateTime) : IRequestHandler<JoinSessionInputPort, Result<JoinSessionResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionRepository SessionRepository = sessionRepository;
    private readonly IDateTime DateTime = dateTime;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<JoinSessionResponse>> Handle(JoinSessionInputPort request, CancellationToken cancellationToken)
    {
        var _Session = await this.SessionRepository.GetAsync(request.sessionId, cancellationToken);
        if (_Session == null)
        {
            return Result<JoinSessionResponse>.Failure(new Error(ErrorType.Unexpected, "marketsim_session", $"the session with id {request.sessionId} cannot be found."));
        }
        return new JoinSessionResponse(_Session.ID, _Session.StartedAt);
    }

    #endregion
}
