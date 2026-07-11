using MarketSimApi.Application.Simulation;
using MarketSimApi.Application.Simulation.Determinism;
using MarketSimApi.Infrastructure.Persistence;
using Xunit;

namespace MarketSimApi.Tests;

// Proves the property the seeded challenges stand on: the market is a pure function of
// (seed, catalogue, speed level, tick count). Two runs of the same scenario must produce a
// bit-identical tick stream, fingerprinted by TickDigest.
public class DeterminismTests
{
    #region - - - Methods - - -

    [Fact]
    public void SameSeed_ProducesIdenticalDigest()
    {
        var _FirstRun = RunBaseline(seed: 12345, speedLevel: 0, tickCount: 300);
        var _SecondRun = RunBaseline(seed: 12345, speedLevel: 0, tickCount: 300);

        Assert.Equal(_FirstRun, _SecondRun);
    }

    [Fact]
    public void DifferentSeeds_ProduceDifferentDigests()
    {
        var _FirstRun = RunBaseline(seed: 12345, speedLevel: 0, tickCount: 300);
        var _SecondRun = RunBaseline(seed: 54321, speedLevel: 0, tickCount: 300);

        Assert.NotEqual(_FirstRun, _SecondRun);
    }

    [Fact]
    public void HighSpeedRuns_AreAlsoDeterministic()
    {
        var _FirstRun = RunBaseline(seed: 777, speedLevel: 4, tickCount: 600);
        var _SecondRun = RunBaseline(seed: 777, speedLevel: 4, tickCount: 600);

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
            RunBaseline(SeedData.DayTraderSprintSeed, speedLevel: 0, tickCount: 600));

        Assert.Equal(
            SeedData.IntradayRushDigest,
            RunBaseline(SeedData.IntradayRushSeed, speedLevel: 1, tickCount: 1800));

        Assert.Equal(
            SeedData.PortfolioMasterDigest,
            RunBaseline(SeedData.PortfolioMasterSeed, speedLevel: 4, tickCount: 600));
    }

    // Runs a headless baseline (opening snapshot + tickCount steps, no user interference) exactly
    // the way the hub runs a seeded challenge, and returns its digest.
    private static string RunBaseline(long seed, int speedLevel, int tickCount)
    {
        var _Catalogue = LoadOrderedCatalogue();
        var _ScenarioSeed = new SimulationSeed(unchecked((ulong)seed), ShockCatalogueHasher.Hash(_Catalogue));
        var _Market = new SessionMarket(
            new SessionMarketConfig(_ScenarioSeed, SeedData.ChallengeSimStartTime, speedLevel),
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
