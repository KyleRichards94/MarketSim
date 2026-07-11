namespace MarketSimApi.Application.Simulation.Determinism;

// Blackman & Vigna's xoshiro256** — a fast, high-quality PRNG with a 256-bit state. One instance
// per stream (per bot, per instrument concern, ...). The four state words are expanded from a
// single 64-bit stream seed via SplitMix64, per the authors' recommendation. Pinned by
// implementation: this code IS the spec, so a published scenario seed replays identically on any
// future runtime.
public sealed class Xoshiro256StarStar : IRandomSource
{
    #region - - - Fields - - -

    private ulong m_State0;
    private ulong m_State1;
    private ulong m_State2;
    private ulong m_State3;

    #endregion

    #region - - - Constructors - - -

    public Xoshiro256StarStar(ulong streamSeed)
    {
        var _Expander = new SplitMix64(streamSeed);
        this.m_State0 = _Expander.Next();
        this.m_State1 = _Expander.Next();
        this.m_State2 = _Expander.Next();
        this.m_State3 = _Expander.Next();

        // The all-zero state is the one invalid state (the generator would emit zeros forever).
        if ((this.m_State0 | this.m_State1 | this.m_State2 | this.m_State3) == 0UL)
            this.m_State0 = 0x9E3779B97F4A7C15UL;
    }

    #endregion

    #region - - - Methods - - -

    public ulong NextUInt64()
    {
        var _Result = RotateLeft(this.m_State1 * 5UL, 7) * 9UL;
        var _Temp = this.m_State1 << 17;

        this.m_State2 ^= this.m_State0;
        this.m_State3 ^= this.m_State1;
        this.m_State1 ^= this.m_State2;
        this.m_State0 ^= this.m_State3;
        this.m_State2 ^= _Temp;
        this.m_State3 = RotateLeft(this.m_State3, 45);

        return _Result;
    }

    public double NextDouble() => (this.NextUInt64() >> 11) * (1.0 / (1UL << 53));

    public int NextInt(int minInclusive, int maxExclusive)
    {
        var _Range = (ulong)(maxExclusive - minInclusive);
        return minInclusive + (int)(this.NextUInt64() % _Range);
    }

    private static ulong RotateLeft(ulong value, int shift) => (value << shift) | (value >> (64 - shift));

    #endregion
}
