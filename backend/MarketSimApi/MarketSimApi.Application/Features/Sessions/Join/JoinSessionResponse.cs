namespace MarketSimApi.Application.Features.Sessions.Join
{
    // The run's resolved configuration, snapshotted at start. The hub builds the market from this
    // — seed, sim epoch, speed and budget — so a seeded challenge comes up identically wherever
    // and whenever it is joined.
    public sealed record JoinSessionResponse(
        Guid SessionID,
        DateTime StartedAt,
        long Seed,
        DateTime SimStartTime,
        int SpeedLevel,
        bool SpeedLocked,
        int? TickBudget);
}
