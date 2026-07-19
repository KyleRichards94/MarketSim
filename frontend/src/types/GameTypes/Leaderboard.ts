// Mirrors LeaderboardResponse: best finalized run per user for one published game-type.
export type LeaderboardEntry = {
    userId: string;
    userName: string;
    finalEquity: number;
    startingCash: number;
    realizedPnL: number;
    tradesUsed: number;
    completedAtUtc: string;
};

export type LeaderboardResponse = {
    definitionId: string;
    definitionName: string;
    baselineDigest: string;
    totalParticipants: number;
    entries: LeaderboardEntry[];
};
