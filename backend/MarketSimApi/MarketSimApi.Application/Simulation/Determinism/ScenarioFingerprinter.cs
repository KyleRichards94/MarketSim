namespace MarketSimApi.Application.Simulation.Determinism;

// Drives the SAME headless warm-up the golden-master tests use (opening snapshot + N Step()s over
// a TickDigest), but from a definition's resolved policies + the live catalogue — this is the
// load-bearing step of "publish": it produces the CatalogueHash (what catalogue/universe the game
// was authored against) and the BaselineDigest (the fairness proof that every player faces the
// identical market). Also returns the opening tape so the builder can preview "the exact market
// players will face" before committing.
public static class ScenarioFingerprinter
{
    #region - - - Nested Types - - -

    public sealed record OpeningQuote(string Symbol, string Sector, decimal LastPrice);

    // BaselineDigest is null when the scenario isn't a bounded, fixed baseline (no tick budget /
    // digest not requested) — there is then nothing to pin, only an opening tape to preview.
    public sealed record Fingerprint(long CatalogueHash, string? BaselineDigest, IReadOnlyList<OpeningQuote> OpeningTape);

    #endregion

    #region - - - Methods - - -

    public static Fingerprint Compute(
        long seed,
        double simSpanSeconds,
        DateTime simStartTime,
        int? tickBudget,
        IReadOnlyList<TradingSymbol>? universe,
        NewsArrivalPolicy? newsPolicy,
        IReadOnlyList<ShockTemplate> catalogue,
        bool computeDigest)
    {
        var _CatalogueHash = ShockCatalogueHasher.Hash(catalogue);
        var _ScenarioSeed = new SimulationSeed(unchecked((ulong)seed), _CatalogueHash);
        var _Market = new SessionMarket(
            new SessionMarketConfig(_ScenarioSeed, simStartTime, TimeSpan.FromSeconds(simSpanSeconds), null, universe, newsPolicy),
            catalogue);

        var _Snapshot = _Market.Snapshot();
        var _OpeningTape = _Snapshot.Instruments
            .Select(instrument => new OpeningQuote(instrument.Symbol, instrument.Sector, instrument.LastPrice))
            .ToList();

        string? _Digest = null;
        if (computeDigest && tickBudget is > 0)
        {
            var _TickDigest = new TickDigest();
            _TickDigest.Append(_Snapshot);
            for (var _TickIndex = 0; _TickIndex < tickBudget.Value; _TickIndex++)
                _TickDigest.Append(_Market.Step());

            _Digest = _TickDigest.Value;
        }

        return new Fingerprint(unchecked((long)_CatalogueHash), _Digest, _OpeningTape);
    }

    #endregion
}
