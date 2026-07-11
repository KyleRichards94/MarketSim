using System.Globalization;

namespace MarketSimApi.Application.Simulation.Determinism;

// Fingerprints the shock catalogue a scenario was authored against. The hash feeds every derived
// stream (via SimulationSeed), so editing the catalogue in the portal changes the fingerprint and
// the golden-master digest goes red instead of a published scenario silently drifting.
public static class ShockCatalogueHasher
{
    #region - - - Methods - - -

    // Templates MUST be supplied in a stable order (order by ID) — the hash is order-sensitive.
    public static ulong Hash(IReadOnlyList<ShockTemplate> orderedTemplates)
    {
        var _Hash = StableHash.OfText("shock-catalogue-v1");

        foreach (var _Template in orderedTemplates)
        {
            _Hash = StableHash.Combine(_Hash, StableHash.OfText(_Template.Id.ToString("N")));
            _Hash = StableHash.Combine(_Hash, StableHash.OfText(_Template.Sector));
            _Hash = StableHash.Combine(_Hash, StableHash.OfText(_Template.Headline));
            _Hash = StableHash.Combine(_Hash, (ulong)(long)_Template.DirectionSign);
            _Hash = StableHash.Combine(_Hash, StableHash.OfText(_Template.Magnitude.ToString(CultureInfo.InvariantCulture)));
            _Hash = StableHash.Combine(_Hash, (ulong)(long)_Template.DurationSeconds);
        }

        return _Hash;
    }

    #endregion
}
