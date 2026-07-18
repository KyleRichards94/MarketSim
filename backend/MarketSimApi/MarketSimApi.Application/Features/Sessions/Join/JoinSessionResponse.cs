namespace MarketSimApi.Application.Features.Sessions.Join
{
    // The run's resolved configuration, snapshotted at start. The hub builds the market from this
    // — seed, sim epoch, span, pacing and budget — so a seeded challenge comes up identically
    // wherever and whenever it is joined.
    public sealed record JoinSessionResponse(
        Guid SessionID,
        DateTime StartedAt,
        long Seed,
        DateTime SimStartTime,
        double SimSpanPerTickSeconds,
        int TickRateMs,
        bool TickRateLocked,
        int? TickBudget,
        // The run's asset pool (ordered JSON array of ticker codes); null => the full static grid.
        string? UniverseSymbolsJson,
        // The run's news arrival policy (serialises by name; null interval => classic 120).
        Domain.Entities.NewsMode NewsMode,
        int? NewsSpawnIntervalTicks);
}
