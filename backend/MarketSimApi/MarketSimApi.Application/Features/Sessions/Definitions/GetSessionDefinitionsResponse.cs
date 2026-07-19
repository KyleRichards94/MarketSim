namespace MarketSimApi.Application.Features.Sessions.Definitions
{
    public sealed record GetSessionDefinitionsResponse(IReadOnlyList<SessionDefinitionBody> definitions);

    public sealed record SessionDefinitionBody(
        Guid id,
        string name,
        string description,
        string seedPolicy,
        string tickRatePolicy,
        int tickRateMs,
        double simSpanPerTickSeconds,
        // Player-layer knobs — safe to publish (they shape the account, not the scenario).
        decimal startingCash,
        int maxTradesPerRun,
        string durationPolicy,
        int? tickBudget,
        string? baselineDigest,
        // The asset pool as ordered ticker codes; empty => the full static grid.
        IReadOnlyList<string> universeSymbols,
        // Cover-art ref (serve via GET api/sessiondefinitions/backplates/{ref}); null => no art.
        string? backplateImageRef,
        // News arrival ("OpenRandom" | "None" | "TurnBased") — lets the lobby label the tapes.
        string newsMode,
        int? newsSpawnIntervalTicks,
        int? ticksPerTurn,
        int? storiesPerWave,
        string? actionWindowMode,
        int? actionWindowSeconds);
}
