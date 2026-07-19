using MarketSimApi.Application.Simulation;
using MarketSimApi.Application.Simulation.Determinism;
using MarketSimApi.Domain.Entities;
using MarketSimApi.Application.Simulation.Strategies;
using MarketSimApi.Infrastructure.Persistence;
using Xunit;

namespace MarketSimApi.Tests;

// Proves the property the seeded challenges stand on: the market is a pure function of
// (seed, catalogue, sim span per tick, tick count). The wall-clock tick RATE is not an engine
// input at all — pacing lives in the hub — so it can never affect these digests.
public class DeterminismTests
{
    #region - - - Methods - - -

    [Fact]
    public void SameSeed_ProducesIdenticalDigest()
    {
        var _FirstRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300);
        var _SecondRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300);

        Assert.Equal(_FirstRun, _SecondRun);
    }

    [Fact]
    public void DifferentSeeds_ProduceDifferentDigests()
    {
        var _FirstRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300);
        var _SecondRun = RunBaseline(seed: 54321, simSpanSeconds: 1.0, tickCount: 300);

        Assert.NotEqual(_FirstRun, _SecondRun);
    }

    [Fact]
    public void LongHorizonRuns_AreAlsoDeterministic()
    {
        var _FirstRun = RunBaseline(seed: 777, simSpanSeconds: 23400.0, tickCount: 600);
        var _SecondRun = RunBaseline(seed: 777, simSpanSeconds: 23400.0, tickCount: 600);

        Assert.Equal(_FirstRun, _SecondRun);
    }

    // The golden master: the fingerprints seeded into the database (SeedData) must match what the
    // engine actually produces. If the engine, the pinned PRNG, or the news catalogue drifts,
    // this goes red BEFORE a published scenario silently becomes a different market.
    [Fact]
    public void SeededChallengeDefinitions_MatchTheirPinnedFingerprints()
    {
        var _CatalogueHash = LoadCatalogueHash();
        Assert.Equal(SeedData.ExpectedCatalogueHash, unchecked((long)_CatalogueHash));

        Assert.Equal(
            SeedData.DayTraderSprintDigest,
            RunBaseline(SeedData.DayTraderSprintSeed, simSpanSeconds: 1.0, tickCount: 1200));

        Assert.Equal(
            SeedData.IntradayRushDigest,
            RunBaseline(SeedData.IntradayRushSeed, simSpanSeconds: 60.0, tickCount: 1800));

        Assert.Equal(
            SeedData.PortfolioMasterDigest,
            RunBaseline(SeedData.PortfolioMasterSeed, simSpanSeconds: 23400.0, tickCount: 600));
    }

    // The bot mix is part of the scenario: the same seed under a different population recipe
    // is a verifiably different market (and reproducibly so) — the property that lets
    // SessionDefinition grow a per-game-type mix without silently corrupting pinned digests.
    [Fact]
    public void ADifferentBotMix_IsADifferentScenario_AndStillDeterministic()
    {
        var _ThinMix = new BotMix(
            populationScale: 2,
            archetypes:
            [
                new BotArchetype("mm", 5, stream => new MarketMakerStrategy(stream)),
                new BotArchetype("noise", 5, stream => new RandomStrategy(stream)),
            ]);

        var _DefaultRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300);
        var _ThinFirstRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300, _ThinMix);
        var _ThinSecondRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300, _ThinMix);

        Assert.NotEqual(_DefaultRun, _ThinFirstRun);
        Assert.Equal(_ThinFirstRun, _ThinSecondRun);
    }

    // The asset pool is a scenario input: the same seed over a different (or reordered) universe is
    // a verifiably different market, and reproducibly so — the property the per-definition universe
    // (Admin Gametype Builder) stands on. A null universe must reproduce the full-grid digests the
    // pinned golden masters above already assert, so back-compat is covered by those.
    [Fact]
    public void ADifferentUniverse_IsADifferentScenario_AndStillDeterministic()
    {
        IReadOnlyList<TradingSymbol> _TechOnly = [TradingSymbol.Nova, TradingSymbol.Byte, TradingSymbol.Qbit];

        var _FullGrid = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300);
        var _SubsetFirstRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300, universe: _TechOnly);
        var _SubsetSecondRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300, universe: _TechOnly);

        Assert.NotEqual(_FullGrid, _SubsetFirstRun);
        Assert.Equal(_SubsetFirstRun, _SubsetSecondRun);
    }

    // Order is determinism-critical: the per-symbol streams are derived in universe order, so the
    // same set in a different order is a different fingerprint (why the drag-drop board's order is
    // locked into the digest at publish).
    [Fact]
    public void ReorderingTheUniverse_ChangesTheDigest()
    {
        IReadOnlyList<TradingSymbol> _Order1 = [TradingSymbol.Nova, TradingSymbol.Byte, TradingSymbol.Qbit];
        IReadOnlyList<TradingSymbol> _Order2 = [TradingSymbol.Qbit, TradingSymbol.Byte, TradingSymbol.Nova];

        var _FirstOrder = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300, universe: _Order1);
        var _SecondOrder = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300, universe: _Order2);

        Assert.NotEqual(_FirstOrder, _SecondOrder);
    }

    // News arrival is a scenario input (News Delivery Modes): the same seed with news OFF is a
    // verifiably different, reproducible market — and thanks to per-purpose stream independence
    // it's a clean baseline, not a perturbed one. The pinned golden masters above already prove
    // the default (no explicit policy) reproduces the classic continuous tape byte-for-byte.
    [Fact]
    public void NewsOff_IsADifferentScenario_AndStillDeterministic()
    {
        var _NewsOff = new NewsArrivalPolicy(NewsMode.None, 120.0);

        var _ContinuousTape = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300);
        var _SilentFirstRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300, newsPolicy: _NewsOff);
        var _SilentSecondRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300, newsPolicy: _NewsOff);

        Assert.NotEqual(_ContinuousTape, _SilentFirstRun);
        Assert.Equal(_SilentFirstRun, _SilentSecondRun);
    }

    // The spawn cadence is part of the schedule, so a faster tape re-fingerprints the scenario.
    [Fact]
    public void ADifferentSpawnInterval_IsADifferentScenario_AndStillDeterministic()
    {
        var _FastTape = new NewsArrivalPolicy(NewsMode.OpenRandom, 30.0);

        var _DefaultCadence = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300);
        var _FastFirstRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300, newsPolicy: _FastTape);
        var _FastSecondRun = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 300, newsPolicy: _FastTape);

        Assert.NotEqual(_DefaultCadence, _FastFirstRun);
        Assert.Equal(_FastFirstRun, _FastSecondRun);
    }

    // TurnBased schedule fields are digest-bearing: same seed reproduces the same waves; a
    // different TicksPerTurn is a different scenario.
    [Fact]
    public void TurnBasedWaves_AreDeterministic_AndCadenceReFingerprints()
    {
        var _Waves = new NewsArrivalPolicy(NewsMode.TurnBased, 0, TicksPerTurn: 40, StoriesPerWave: 3);
        var _FasterTurns = new NewsArrivalPolicy(NewsMode.TurnBased, 0, TicksPerTurn: 20, StoriesPerWave: 3);

        var _First = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 200, newsPolicy: _Waves);
        var _Second = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 200, newsPolicy: _Waves);
        var _DifferentCadence = RunBaseline(seed: 12345, simSpanSeconds: 1.0, tickCount: 200, newsPolicy: _FasterTurns);

        Assert.Equal(_First, _Second);
        Assert.NotEqual(_First, _DifferentCadence);
    }

    // The publish pipeline (Admin Gametype Builder) fingerprints a definition through the SAME
    // warm-up as the hub/golden master. Proving it reproduces a pinned digest is proof that
    // "publish" pins the real market players face — not a parallel, drifting computation.
    [Fact]
    public void PublishFingerprinter_ReproducesThePinnedDigest_ForASeededChallenge()
    {
        var _Catalogue = LoadOrderedCatalogue();

        var _Fingerprint = ScenarioFingerprinter.Compute(
            SeedData.DayTraderSprintSeed,
            simSpanSeconds: 1.0,
            SeedData.ChallengeSimStartTime,
            tickBudget: 1200,
            universe: null,
            newsPolicy: null,
            catalogue: _Catalogue,
            computeDigest: true);

        Assert.Equal(SeedData.DayTraderSprintDigest, _Fingerprint.BaselineDigest);
        Assert.Equal(SeedData.ExpectedCatalogueHash, _Fingerprint.CatalogueHash);
        Assert.Equal(TradingSymbol.All.Count, _Fingerprint.OpeningTape.Count);
    }

    // Runs a headless baseline (opening snapshot + tickCount steps, no user interference) exactly
    // the way the hub runs a seeded challenge, and returns its digest.
    private static string RunBaseline(long seed, double simSpanSeconds, int tickCount, BotMix? botMix = null, IReadOnlyList<TradingSymbol>? universe = null, NewsArrivalPolicy? newsPolicy = null)
    {
        var _Catalogue = LoadOrderedCatalogue();
        var _ScenarioSeed = new SimulationSeed(unchecked((ulong)seed), ShockCatalogueHasher.Hash(_Catalogue));
        var _Market = new SessionMarket(
            new SessionMarketConfig(_ScenarioSeed, SeedData.ChallengeSimStartTime, TimeSpan.FromSeconds(simSpanSeconds), botMix, universe, newsPolicy),
            _Catalogue);

        var _Digest = new TickDigest();
        _Digest.Append(_Market.Snapshot());
        for (var _TickIndex = 0; _TickIndex < tickCount; _TickIndex++)
            _Digest.Append(_Market.Step());

        return _Digest.Value;
    }

    // The same catalogue the hub loads: the seeded news events, in stable ID order.
    private static List<ShockTemplate> LoadOrderedCatalogue()
        => NewsSeedData.Build()
            .OrderBy(newsEvent => newsEvent.ID)
            .Select(ShockTemplate.FromEntity)
            .ToList();

    private static ulong LoadCatalogueHash()
        => ShockCatalogueHasher.Hash(LoadOrderedCatalogue());

    #endregion
}
