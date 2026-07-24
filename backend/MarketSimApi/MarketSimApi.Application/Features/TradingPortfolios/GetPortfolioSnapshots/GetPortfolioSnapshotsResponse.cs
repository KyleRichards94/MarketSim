namespace MarketSimApi.Application.Features.Portfolios.GetPortfolioSnapshots
{
    // The portfolio's replay reel: every journaled account frame in tick order. Stepping the
    // seeded market to each TickIndex reproduces the market the frame was marked against, so a
    // client can play the session back with prices and portfolio in lockstep. Positions stays
    // the journaled JSON — the client parses it the same way it parses the live stream's shape.
    public sealed record GetPortfolioSnapshotsResponse(
        Guid PortfolioID,
        Guid SessionID,
        IReadOnlyList<PortfolioSnapshotBody> Snapshots);

    public sealed record PortfolioSnapshotBody(
        long TickIndex,
        DateTime SimTime,
        DateTime CapturedAt,
        decimal Cash,
        decimal Equity,
        decimal RealizedPnL,
        string PositionsJson);
}
