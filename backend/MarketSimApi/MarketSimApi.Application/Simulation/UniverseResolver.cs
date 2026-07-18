using System.Text.Json;

namespace MarketSimApi.Application.Simulation;

// Resolves a definition's stored asset pool (an ordered JSON array of ticker codes) into ordered
// TradingSymbol identities for the engine. This is the boundary the TradingSymbol smart-enum
// anticipated: "per-definition universes later mean resolving a list like this from the DB /
// SessionDefinition instead of the static one."
//
// Null/empty/unresolvable => null, and the engine falls back to the full static grid — so legacy
// definitions and free play keep the 4x3 board and their pinned digests. ORDER is preserved: the
// per-symbol streams are derived in universe order, so it is determinism-critical.
public static class UniverseResolver
{
    #region - - - Methods - - -

    public static IReadOnlyList<TradingSymbol>? Resolve(string? universeSymbolsJson)
    {
        if (string.IsNullOrWhiteSpace(universeSymbolsJson))
            return null;

        List<string>? _Codes;
        try
        {
            _Codes = JsonSerializer.Deserialize<List<string>>(universeSymbolsJson);
        }
        catch (JsonException)
        {
            return null;
        }

        if (_Codes is null || _Codes.Count == 0)
            return null;

        var _Resolved = new List<TradingSymbol>(_Codes.Count);
        foreach (var _Code in _Codes)
            if (TradingSymbol.TryFromCode(_Code, out var _Symbol))
                _Resolved.Add(_Symbol);

        return _Resolved.Count == 0 ? null : _Resolved;
    }

    #endregion
}
