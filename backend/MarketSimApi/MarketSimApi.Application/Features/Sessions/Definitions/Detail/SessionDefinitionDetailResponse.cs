namespace MarketSimApi.Application.Features.Sessions.Definitions.Detail;

// Admin-only view of a game-type. This carries FixedSeed and SimStartTime, which the PUBLIC
// catalogue (GET api/sessions/definitions) must never expose: the seed is the scenario — a player
// holding it could re-run the market offline and know the tape in advance. Admins author these,
// so the builder reads them from here to round-trip an edit faithfully.
public sealed record SessionDefinitionDetailResponse(
    Guid id,
    string name,
    string description,
    string seedPolicy,
    long? fixedSeed,
    double simSpanPerTickSeconds,
    decimal startingCash,
    int maxTradesPerRun,
    string tickRatePolicy,
    int tickRateMs,
    string durationPolicy,
    int? tickBudget,
    DateTime? simStartTime,
    IReadOnlyList<string> universeSymbols,
    string newsMode,
    int? newsSpawnIntervalTicks,
    int? ticksPerTurn,
    int? storiesPerWave,
    string? actionWindowMode,
    int? actionWindowSeconds,
    string? backplateImageRef,
    long? catalogueHash,
    string? baselineDigest,
    bool isPublished);
