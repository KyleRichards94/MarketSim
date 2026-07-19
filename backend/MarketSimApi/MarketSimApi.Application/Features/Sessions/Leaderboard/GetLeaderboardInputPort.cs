using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Leaderboard;

public sealed record GetLeaderboardInputPort(Guid DefinitionID) : IRequest<Result<LeaderboardResponse>>;

// The board for one published game-type: best finalized run per user, richest first. A
// re-published market (new digest) forks a fresh, empty board by construction.
// totalParticipants is every distinct scorer on this digest (not capped by the entry slice)
// so the results overlay can say "You placed #7 of 34."
public sealed record LeaderboardResponse(
    Guid definitionId,
    string definitionName,
    string baselineDigest,
    int totalParticipants,
    IReadOnlyList<LeaderboardEntry> entries);

public sealed record LeaderboardEntry(
    Guid userId,
    string userName,
    decimal finalEquity,
    decimal startingCash,
    decimal realizedPnL,
    int tradesUsed,
    DateTime completedAtUtc);
