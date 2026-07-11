namespace MarketSimApi.Application.Simulation.Determinism;

// The identity of a reproducible market run: the published master seed plus a fingerprint of the
// shock catalogue it was authored against. Every random stream in the simulation is derived from
// this — same SimulationSeed, same market, verifiably.
//
// Streams are derived per PURPOSE + entity ids (e.g. ("bot", "NOVA", 7)), so each consumer owns an
// independent generator. Adding a new consumer somewhere never perturbs any existing stream, and
// instruments could later step in parallel while staying deterministic.
public readonly record struct SimulationSeed(ulong MasterSeed, ulong CatalogueHash)
{
    #region - - - Methods - - -

    public IRandomSource CreateStream(string purpose)
        => this.BuildStream(StableHash.OfText(purpose));

    public IRandomSource CreateStream(string purpose, string entityId)
        => this.BuildStream(StableHash.Combine(StableHash.OfText(purpose), StableHash.OfText(entityId)));

    public IRandomSource CreateStream(string purpose, string entityId, int index)
        => this.BuildStream(StableHash.Combine(
            StableHash.Combine(StableHash.OfText(purpose), StableHash.OfText(entityId)),
            (ulong)index));

    private Xoshiro256StarStar BuildStream(ulong purposeHash)
        => new(this.MasterSeed ^ this.CatalogueHash ^ purposeHash);

    #endregion
}
