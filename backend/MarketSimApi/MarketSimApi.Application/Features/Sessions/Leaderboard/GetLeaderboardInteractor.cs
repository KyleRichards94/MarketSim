using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Leaderboard;

public sealed class GetLeaderboardInteractor(
    ISessionDefinitionRepository sessionDefinitions,
    IChallengeRunRepository challengeRuns,
    IUserRepository users) : IRequestHandler<GetLeaderboardInputPort, Result<LeaderboardResponse>>
{
    #region - - - Fields - - -

    private const int MaxEntries = 50;

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;
    private readonly IChallengeRunRepository ChallengeRuns = challengeRuns;
    private readonly IUserRepository Users = users;

    private static readonly Error NotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    private static readonly Error NotPublished =
        Error.Conflict("leaderboard.not_published", "This game-type has no pinned baseline — publish it before it can carry a board.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<LeaderboardResponse>> Handle(GetLeaderboardInputPort request, CancellationToken cancellationToken)
    {
        var _Definition = await this.SessionDefinitions.GetAsync(request.DefinitionID, cancellationToken);

        if (_Definition is null)
            return Result<LeaderboardResponse>.Failure(NotFound);
        if (_Definition.BaselineDigest is null)
            return Result<LeaderboardResponse>.Failure(NotPublished);

        var _TotalParticipants = await this.ChallengeRuns.CountParticipantsAsync(
            _Definition.ID, _Definition.BaselineDigest, cancellationToken);

        // Best run per user against the current digest, richest first. Fetch a top slice and
        // keep each user's first appearance — exact for every user who can reach the board,
        // since a user absent from the slice cannot outrank the 50 users who appear before them.
        var _TopRuns = await this.ChallengeRuns.GetTopByEquityAsync(
            _Definition.ID, _Definition.BaselineDigest, MaxEntries * 10, cancellationToken);

        var _BestRuns = _TopRuns
            .DistinctBy(run => run.UserID)
            .Take(MaxEntries)
            .ToList();

        var _NamesById = (await this.Users.FindByIDsAsync(_BestRuns.Select(run => run.UserID), cancellationToken))
            .ToDictionary(user => user.ID, user => user.UserName);

        return new LeaderboardResponse(
            _Definition.ID,
            _Definition.Name,
            _Definition.BaselineDigest,
            _TotalParticipants,
            _BestRuns
                .Select(run => new LeaderboardEntry(
                    run.UserID,
                    _NamesById.GetValueOrDefault(run.UserID, "unknown"),
                    run.FinalEquity, run.StartingCash, run.RealizedPnL, run.TradesUsed, run.CompletedAtUtc))
                .ToList());
    }

    #endregion
}
