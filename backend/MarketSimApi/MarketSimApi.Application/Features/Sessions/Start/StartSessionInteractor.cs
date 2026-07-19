using System.Security.Cryptography;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Application.Sessions;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Start;

// Starts one RUN of a game-type: loads the SessionDefinition, resolves its policies (draws or
// copies the seed, fixes the speed level, copies the tick budget), and snapshots everything onto
// the TradingSession row so the run is self-describing even if the definition is edited later.
public sealed class StartSessionInteractor(
    ISessionRepository sessions,
    ISessionDefinitionRepository sessionDefinitions,
    IUserRepository users,
    IUserActiveSessionRegistry activeSessions,
    IDateTime dateTime) : IRequestHandler<StartSessionInputPort, Result<StartSessionResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionRepository Sessions = sessions;
    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;
    private readonly IUserRepository Users = users;
    private readonly IUserActiveSessionRegistry ActiveSessions = activeSessions;
    private readonly IDateTime DateTime = dateTime;

    private static readonly Error DefinitionNotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<StartSessionResponse>> Handle(StartSessionInputPort request, CancellationToken cancellationToken)
    {
        var _UserId = await AuthenticatedUserResolver.ResolveUserIdAsync(this.Users, request.UserName, cancellationToken);
        if (_UserId is { } userId)
        {
            var _Blocked = UserActiveSessionPolicy.BlockIfInAnotherSession(this.ActiveSessions, userId, permittedSessionId: null);
            if (_Blocked is not null)
                return Result<StartSessionResponse>.Failure(_Blocked);
        }

        SessionDefinition? _Definition = null;
        if (request.DefinitionID.HasValue)
        {
            _Definition = await this.SessionDefinitions.GetAsync(request.DefinitionID.Value, cancellationToken);
            if (_Definition is null)
                return Result<StartSessionResponse>.Failure(DefinitionNotFound);
        }

        var _StartedAt = this.DateTime.UtcNow();
        var _Session = SessionRunResolver.Snapshot(_Definition, _StartedAt);

        await this.Sessions.CreateAsync(_Session, cancellationToken);

        if (_UserId is { } startedUserId
            && !this.ActiveSessions.TryEnter(startedUserId, _Session.ID, out _))
        {
            return Result<StartSessionResponse>.Failure(UserActiveSessionPolicy.AlreadyActive);
        }

        return new StartSessionResponse(
            _Session.ID,
            _Session.StartedAt,
            _Session.DefinitionID,
            _Definition?.Name ?? "Free Play (ad-hoc)",
            _Session.TickRateMs,
            _Session.TickRateLocked,
            _Session.TickBudget,
            _Session.StartingCash,
            _Session.MaxTradesPerRun);
    }

    #endregion
}
