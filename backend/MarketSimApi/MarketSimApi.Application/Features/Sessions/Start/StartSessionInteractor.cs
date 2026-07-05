using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Start;

public sealed class StartSessionInteractor(ISessionRepository sessions, IDateTime dateTime) : IRequestHandler<StartSessionInputPort, Result<StartSessionResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionRepository Sessions = sessions;
    private readonly IDateTime DateTime = dateTime;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<StartSessionResponse>> Handle(StartSessionInputPort request, CancellationToken cancellationToken)
    {
        var _Session = new TradingSession()
        {
            ID = Guid.NewGuid(),
            StartedAt = this.DateTime.UtcNow(),
        };

        await this.Sessions.CreateAsync(_Session, cancellationToken);

        return new StartSessionResponse(_Session.ID, _Session.StartedAt);
    }

    #endregion
}
