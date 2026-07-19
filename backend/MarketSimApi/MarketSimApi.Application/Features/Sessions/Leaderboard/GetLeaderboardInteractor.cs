using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MarketSimApi.Application.Features.Sessions.Leaderboard;

public sealed class GetLeaderboardInteractor(IMarketSimDbContext dbContext) : IRequestHandler<GetLeaderboardInputPort, Result<LeaderboardResponse>>
{
    #region - - - Fields - - -

    private const int MaxEntries = 50;

    private readonly IMarketSimDbContext DbContext = dbContext;

    private static readonly Error NotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    private static readonly Error NotPublished =
        Error.Conflict("leaderboard.not_published", "This game-type has no pinned baseline — publish it before it can carry a board.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<LeaderboardResponse>> Handle(GetLeaderboardInputPort request, CancellationToken cancellationToken)
    {
        var _Definition = await this.DbContext.SessionDefinitions
            .AsNoTracking()
            .FirstOrDefaultAsync(definition => definition.ID == request.DefinitionID, cancellationToken);

        if (_Definition is null)
            return Result<LeaderboardResponse>.Failure(NotFound);
        if (_Definition.BaselineDigest is null)
            return Result<LeaderboardResponse>.Failure(NotPublished);

        // Best run per user against the current digest, richest first. EF cannot translate
        // grouped-First, so fetch the top slice ordered by equity and keep each user's first
        // appearance — exact for every user who can reach the board, since a user absent from
        // the slice cannot outrank the 50 users who appear before them.
        var _TopRuns = await this.DbContext.ChallengeRuns
            .AsNoTracking()
            .Where(run => run.DefinitionID == _Definition.ID && run.BaselineDigest == _Definition.BaselineDigest)
            .OrderByDescending(run => run.FinalEquity)
            .Take(MaxEntries * 10)
            .ToListAsync(cancellationToken);

        var _BestRuns = _TopRuns
            .DistinctBy(run => run.UserID)
            .Take(MaxEntries)
            .ToList();

        var _UserIds = _BestRuns.Select(run => run.UserID).ToList();
        var _NamesById = await this.DbContext.Users
            .AsNoTracking()
            .Where(user => _UserIds.Contains(user.ID))
            .ToDictionaryAsync(user => user.ID, user => user.UserName, cancellationToken);

        return new LeaderboardResponse(
            _Definition.ID,
            _Definition.Name,
            _Definition.BaselineDigest,
            _BestRuns
                .Select(run => new LeaderboardEntry(
                    _NamesById.GetValueOrDefault(run.UserID, "unknown"),
                    run.FinalEquity, run.StartingCash, run.RealizedPnL, run.TradesUsed, run.CompletedAtUtc))
                .ToList());
    }

    #endregion
}
