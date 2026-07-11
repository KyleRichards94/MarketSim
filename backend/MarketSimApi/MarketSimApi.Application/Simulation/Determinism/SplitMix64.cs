namespace MarketSimApi.Application.Simulation.Determinism;

// Sebastiano Vigna's SplitMix64 — the standard generator for expanding one 64-bit seed into the
// larger state other generators need. Used here to derive per-entity stream states from the
// master seed. Pinned by implementation: this code IS the spec.
public struct SplitMix64(ulong state)
{
    #region - - - Fields - - -

    private ulong m_State = state;

    #endregion

    #region - - - Methods - - -

    public ulong Next()
    {
        var _Mixed = this.m_State += 0x9E3779B97F4A7C15UL;
        _Mixed = (_Mixed ^ (_Mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
        _Mixed = (_Mixed ^ (_Mixed >> 27)) * 0x94D049BB133111EBUL;
        return _Mixed ^ (_Mixed >> 31);
    }

    #endregion
}
