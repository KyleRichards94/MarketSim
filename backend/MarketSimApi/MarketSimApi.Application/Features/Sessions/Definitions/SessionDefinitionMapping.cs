using System.Text.Json;
using MarketSimApi.Application.Features.Sessions.Definitions.Detail;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Features.Sessions.Definitions;

// Single place for SessionDefinition field apply + wire projections. Keeps Create/Update/
// list/detail from re-copying the same ~15 fields and ParseUniverse helper.
public static class SessionDefinitionMapping
{
    public static void ApplyUpsert(SessionDefinition definition, UpsertSessionDefinition upsert)
    {
        definition.Name = upsert.Name;
        definition.Description = upsert.Description;
        definition.SeedPolicy = upsert.SeedPolicy;
        definition.FixedSeed = upsert.SeedPolicy == SeedPolicy.Fixed ? upsert.FixedSeed : null;
        definition.SimSpanPerTickSeconds = upsert.SimSpanPerTickSeconds;
        definition.StartingCash = upsert.StartingCash;
        definition.MaxTradesPerRun = upsert.MaxTradesPerRun;
        definition.TickRatePolicy = upsert.TickRatePolicy;
        definition.TickRateMs = upsert.TickRateMs;
        definition.DurationPolicy = upsert.DurationPolicy;
        definition.TickBudget = upsert.DurationPolicy == DurationPolicy.TickBudget ? upsert.TickBudget : null;
        definition.SimStartTime = upsert.SimStartTime;
        definition.UniverseSymbolsJson = SerializeUniverse(upsert.UniverseSymbols);
        definition.NewsMode = upsert.NewsMode;
        definition.NewsSpawnIntervalTicks = upsert.NewsMode == NewsMode.OpenRandom ? upsert.NewsSpawnIntervalTicks : null;
        definition.TicksPerTurn = upsert.NewsMode == NewsMode.TurnBased ? upsert.TicksPerTurn : null;
        definition.StoriesPerWave = upsert.NewsMode == NewsMode.TurnBased ? upsert.StoriesPerWave : null;
        definition.ActionWindowMode = upsert.NewsMode == NewsMode.TurnBased ? upsert.ActionWindowMode : null;
        definition.ActionWindowSeconds = upsert.NewsMode == NewsMode.TurnBased
            && upsert.ActionWindowMode == ActionWindowMode.Timed
            ? upsert.ActionWindowSeconds
            : null;
    }

    public static SessionDefinition CreateFrom(UpsertSessionDefinition upsert)
    {
        var _Definition = new SessionDefinition
        {
            ID = Guid.NewGuid(),
            Name = upsert.Name,
            Description = upsert.Description,
        };
        ApplyUpsert(_Definition, upsert);
        return _Definition;
    }

    public static string? SerializeUniverse(IReadOnlyList<string>? universeSymbols)
        => universeSymbols is { Count: > 0 }
            ? JsonSerializer.Serialize(universeSymbols)
            : null;

    // Empty list is the wire signal for "full static grid" (stored column is null).
    public static IReadOnlyList<string> ParseUniverse(string? universeSymbolsJson)
        => string.IsNullOrWhiteSpace(universeSymbolsJson)
            ? []
            : JsonSerializer.Deserialize<List<string>>(universeSymbolsJson) ?? [];

    public static SessionDefinitionBody ToPublicBody(SessionDefinition definition)
        => new(
            definition.ID,
            definition.Name,
            definition.Description,
            definition.SeedPolicy.ToString(),
            definition.TickRatePolicy.ToString(),
            definition.TickRateMs,
            definition.SimSpanPerTickSeconds,
            definition.StartingCash,
            definition.MaxTradesPerRun,
            definition.DurationPolicy.ToString(),
            definition.TickBudget,
            definition.BaselineDigest,
            ParseUniverse(definition.UniverseSymbolsJson),
            definition.BackplateImageRef,
            definition.NewsMode.ToString(),
            definition.NewsSpawnIntervalTicks,
            definition.TicksPerTurn,
            definition.StoriesPerWave,
            definition.ActionWindowMode?.ToString(),
            definition.ActionWindowSeconds);

    public static SessionDefinitionDetailResponse ToAdminDetail(SessionDefinition definition)
        => new(
            definition.ID,
            definition.Name,
            definition.Description,
            definition.SeedPolicy.ToString(),
            definition.FixedSeed,
            definition.SimSpanPerTickSeconds,
            definition.StartingCash,
            definition.MaxTradesPerRun,
            definition.TickRatePolicy.ToString(),
            definition.TickRateMs,
            definition.DurationPolicy.ToString(),
            definition.TickBudget,
            definition.SimStartTime,
            ParseUniverse(definition.UniverseSymbolsJson),
            definition.NewsMode.ToString(),
            definition.NewsSpawnIntervalTicks,
            definition.TicksPerTurn,
            definition.StoriesPerWave,
            definition.ActionWindowMode?.ToString(),
            definition.ActionWindowSeconds,
            definition.BackplateImageRef,
            definition.CatalogueHash,
            definition.BaselineDigest,
            definition.BaselineDigest is not null);

    // Fingerprinted market inputs — tick RATE, ActionWindow, and name/description are pacing/presentation.
    public static bool MarketInputsChanged(SessionDefinition current, UpsertSessionDefinition upsert)
    {
        var _RequestedUniverseJson = SerializeUniverse(upsert.UniverseSymbols);
        var _RequestedTickBudget = upsert.DurationPolicy == DurationPolicy.TickBudget ? upsert.TickBudget : null;
        var _RequestedNewsSpawn = upsert.NewsMode == NewsMode.OpenRandom ? upsert.NewsSpawnIntervalTicks : null;
        var _RequestedTicksPerTurn = upsert.NewsMode == NewsMode.TurnBased ? upsert.TicksPerTurn : null;
        var _RequestedStoriesPerWave = upsert.NewsMode == NewsMode.TurnBased ? upsert.StoriesPerWave : null;

        return current.SeedPolicy != upsert.SeedPolicy
            || (upsert.SeedPolicy == SeedPolicy.Fixed && current.FixedSeed != upsert.FixedSeed)
            || current.SimSpanPerTickSeconds != upsert.SimSpanPerTickSeconds
            || current.DurationPolicy != upsert.DurationPolicy
            || current.TickBudget != _RequestedTickBudget
            || current.SimStartTime != upsert.SimStartTime
            || current.UniverseSymbolsJson != _RequestedUniverseJson
            || current.NewsMode != upsert.NewsMode
            || current.NewsSpawnIntervalTicks != _RequestedNewsSpawn
            || current.TicksPerTurn != _RequestedTicksPerTurn
            || current.StoriesPerWave != _RequestedStoriesPerWave;
    }
}
