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
    ISessionTerminator sessionTerminator,
    IDateTime dateTime) : IRequestHandler<StartSessionInputPort, Result<StartSessionResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionRepository Sessions = sessions;
    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;
    private readonly IUserActiveSessionRegistry ActiveSessions = activeSessions;
    private readonly ISessionTerminator SessionTerminator = sessionTerminator;
    private readonly IDateTime DateTime = dateTime;

    private static readonly Error DefinitionNotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<StartSessionResponse>> Handle(StartSessionInputPort request, CancellationToken cancellationToken)
    {
        // Single-player: one ephemeral run per user. Starting a new run SUPERSEDES any current one
        // — we terminate it (which writes its final result) rather than resuming it. There is no
        // rejoin: a run lives only while the player is on it, and leaving the page ends it too.
        // [STUB: multiplayer] Trading lobbies will bring back real join/rejoin, where starting a
        // run elsewhere must not tear down a session others are still playing.
        if (request.UserId is { } userId)
            await this.SessionTerminator.TerminateUserSessionAsync(userId, cancellationToken);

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

        return await this.ToResponseAsync(_Session, cancellationToken);
    }

    private async Task<StartSessionResponse> ToResponseAsync(
        TradingSession session,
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
            session.MaxTradesPerRun);
    }

    #endregion
}
