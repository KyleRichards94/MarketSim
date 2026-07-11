using System.Text;

namespace MarketSimApi.Application.Simulation.Determinism;

// FNV-1a 64-bit — a stable, cross-run, cross-version hash for deriving stream identities and
// fingerprinting scenario inputs. string.GetHashCode is randomized per process and must never be
// used for anything a seed depends on.
public static class StableHash
{
    #region - - - Fields - - -

    private const ulong FnvOffsetBasis = 14695981039346656037UL;
    private const ulong FnvPrime = 1099511628211UL;

    #endregion

    #region - - - Methods - - -

    public static ulong OfText(string text)
        => OfBytes(Encoding.UTF8.GetBytes(text));

    public static ulong OfBytes(ReadOnlySpan<byte> bytes)
    {
        var _Hash = FnvOffsetBasis;
        foreach (var _Byte in bytes)
        {
            _Hash ^= _Byte;
            _Hash *= FnvPrime;
        }

        return _Hash;
    }

    // Fold another value into an existing hash (order-sensitive).
    public static ulong Combine(ulong hash, ulong value)
    {
        for (var _ByteIndex = 0; _ByteIndex < 8; _ByteIndex++)
        {
            hash ^= (byte)(value >> (_ByteIndex * 8));
            hash *= FnvPrime;
        }

        return hash;
    }

    #endregion
}
