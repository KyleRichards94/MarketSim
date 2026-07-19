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
    IUserActiveSessionRegistry activeSessions,
    IDateTime dateTime) : IRequestHandler<StartSessionInputPort, Result<StartSessionResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionRepository Sessions = sessions;
    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;
    private readonly IUserActiveSessionRegistry ActiveSessions = activeSessions;
    private readonly IDateTime DateTime = dateTime;

    private static readonly Error DefinitionNotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<StartSessionResponse>> Handle(StartSessionInputPort request, CancellationToken cancellationToken)
    {
        if (request.UserId is { } userId)
        {
            var _ActiveSessionId = this.ActiveSessions.GetActiveSessionId(userId);
            if (_ActiveSessionId is not null)
            {
                var _Existing = await this.Sessions.GetAsync(_ActiveSessionId.Value, cancellationToken);
                if (_Existing is null || _Existing.EndedAt is not null)
                {
                    // Registry outlived the row, or the run finished — clear and start fresh.
                    this.ActiveSessions.Leave(userId, _ActiveSessionId.Value);
                }
                else
                {
                    return await this.ToResponseAsync(_Existing, rejoinSessionId: _ActiveSessionId.Value, cancellationToken);
                }
            }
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

        if (request.UserId is { } startedUserId
            && !this.ActiveSessions.TryEnter(startedUserId, _Session.ID, out _))
        {
            return Result<StartSessionResponse>.Failure(UserActiveSessionPolicy.AlreadyActive);
        }

        return await this.ToResponseAsync(_Session, rejoinSessionId: null, cancellationToken);
    }

    private async Task<StartSessionResponse> ToResponseAsync(
        TradingSession session,
        Guid? rejoinSessionId,
        CancellationToken cancellationToken)
    {
        var _DefinitionName = "Free Play (ad-hoc)";
        if (session.DefinitionID is { } definitionId)
        {
            var _Definition = await this.SessionDefinitions.GetAsync(definitionId, cancellationToken);
            if (_Definition is not null)
                _DefinitionName = _Definition.Name;
        }

        return new StartSessionResponse(
            session.ID,
            session.StartedAt,
            session.DefinitionID,
            _DefinitionName,
            session.TickRateMs,
            session.TickRateLocked,
            session.TickBudget,
            session.StartingCash,
            session.MaxTradesPerRun,
            rejoinSessionId);
    }

    #endregion
}
