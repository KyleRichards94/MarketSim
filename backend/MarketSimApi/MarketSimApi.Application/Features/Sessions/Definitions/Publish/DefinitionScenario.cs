using System.Security.Cryptography;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Simulation;
using MarketSimApi.Application.Simulation.Determinism;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Publish;

// Shared warm-up composition for Publish and Preview: load the live catalogue, resolve the
// definition's universe, and drive the fingerprinter. Kept in one place so the persisted publish
// and the dry-run preview compute byte-identical results from the same inputs.
internal static class DefinitionScenario
{
    // A fixed-seed game whose sim clock isn't pinned would digest differently every run (the tick
    // stream stamps sim time), so preview uses this epoch only as a display fallback; publish
    // refuses to pin a digest without an explicit SimStartTime.
    private static readonly DateTime PreviewEpoch = new(2026, 1, 5, 9, 30, 0, DateTimeKind.Utc);

    public static async Task<ScenarioFingerprinter.Fingerprint> ComputeAsync(
        SessionDefinition definition,
        long seed,
        bool computeDigest,
        INewsEventRepository newsEvents,
        CancellationToken ct)
    {
        var _Catalogue = (await newsEvents.AllAsync(ct))
            .Select(ShockTemplate.FromEntity)
            .ToList();

        var _Universe = UniverseResolver.Resolve(definition.UniverseSymbolsJson);
        var _SimStart = definition.SimStartTime ?? PreviewEpoch;

        return ScenarioFingerprinter.Compute(
            seed,
            definition.SimSpanPerTickSeconds,
            _SimStart,
            definition.TickBudget,
            _Universe,
            NewsArrivalPolicy.Resolve(
                definition.NewsMode,
                definition.NewsSpawnIntervalTicks,
                definition.TicksPerTurn,
                definition.StoriesPerWave),
            _Catalogue,
            computeDigest);
    }

    // Resolve the seed the warm-up runs under: a fixed game pins its own; anything else draws one
    // (only used to render a representative preview tape — never persisted).
    public static long ResolveSeed(SessionDefinition definition)
        => definition is { SeedPolicy: SeedPolicy.Fixed, FixedSeed: not null }
            ? definition.FixedSeed.Value
            : DrawRandomSeed();

    private static long DrawRandomSeed()
    {
        Span<byte> _SeedBytes = stackalloc byte[8];
        RandomNumberGenerator.Fill(_SeedBytes);
        return BitConverter.ToInt64(_SeedBytes);
    }
}
