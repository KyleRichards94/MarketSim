namespace MarketSimApi.Application.Simulation.Determinism;

// A deterministic random stream owned by exactly one consumer (one bot, one instrument's shock
// roll, one sector's baseline pressure, ...). Implementations are pinned algorithms we control —
// never System.Random, whose internals may change between .NET versions and would silently break
// every published scenario seed.
public interface IRandomSource
{
    ulong NextUInt64();

    // Uniform in [0, 1) with 53 bits of precision.
    double NextDouble();

    // Uniform integer in [minInclusive, maxExclusive).
    int NextInt(int minInclusive, int maxExclusive);
}
