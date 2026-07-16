namespace MarketSimApi.Application.Simulation;

// The tradable universe as SMART ENUMERATIONS — the grid lives in one place, as typed
// identities instead of raw (string, string) tuples scattered through the engine. Sectors
// and symbols reference each other, so "which sector is FLOW in" is a property read, never
// a string join. (Per-definition universes later mean resolving a list like this from the
// DB / SessionDefinition instead of the static one.)
//
// DECLARATION ORDER IS DETERMINISM-CRITICAL: seeded stream creation iterates All in order
// (per-symbol and per-sector streams alike), so reordering, renaming, or re-sectoring an
// entry re-fingerprints every pinned scenario — exactly like editing the news catalogue.

// One of the four market sectors. Name is the wire/DB string (news events and shock
// templates key their sector by it).
public sealed class MarketSector
{
    #region - - - Fields - - -

    public static readonly MarketSector Tech = new("Tech");
    public static readonly MarketSector Infrastructure = new("Infrastructure");
    public static readonly MarketSector Commodities = new("Commodities");
    public static readonly MarketSector Social = new("Social");

    public static readonly IReadOnlyList<MarketSector> All = [Tech, Infrastructure, Commodities, Social];

    #endregion

    #region - - - Constructors - - -

    private MarketSector(string name)
        => this.Name = name;

    #endregion

    #region - - - Properties - - -

    public string Name { get; }

    #endregion

    #region - - - Methods - - -

    public override string ToString() => this.Name;

    #endregion
}

// One tradable instrument: its ticker code (the wire/DB string) and the sector it belongs
// to. 4 sectors x 3 stocks, listed in grid order.
public sealed class TradingSymbol
{
    #region - - - Fields - - -

    public static readonly TradingSymbol Nova = new("NOVA", MarketSector.Tech);
    public static readonly TradingSymbol Byte = new("BYTE", MarketSector.Tech);
    public static readonly TradingSymbol Qbit = new("QBIT", MarketSector.Tech);
    public static readonly TradingSymbol Grid = new("GRID", MarketSector.Infrastructure);
    public static readonly TradingSymbol Flow = new("FLOW", MarketSector.Infrastructure);
    public static readonly TradingSymbol Volt = new("VOLT", MarketSector.Infrastructure);
    public static readonly TradingSymbol Ore = new("ORE", MarketSector.Commodities);
    public static readonly TradingSymbol Crud = new("CRUD", MarketSector.Commodities);
    public static readonly TradingSymbol Grln = new("GRLN", MarketSector.Commodities);
    public static readonly TradingSymbol Feed = new("FEED", MarketSector.Social);
    public static readonly TradingSymbol Ping = new("PING", MarketSector.Social);
    public static readonly TradingSymbol Wave = new("WAVE", MarketSector.Social);

    public static readonly IReadOnlyList<TradingSymbol> All =
    [
        Nova, Byte, Qbit,
        Grid, Flow, Volt,
        Ore, Crud, Grln,
        Feed, Ping, Wave,
    ];

    private static readonly Dictionary<string, TradingSymbol> s_ByCode =
        All.ToDictionary(symbol => symbol.Code, StringComparer.Ordinal);

    #endregion

    #region - - - Constructors - - -

    private TradingSymbol(string code, MarketSector sector)
    {
        this.Code = code;
        this.Sector = sector;
    }

    #endregion

    #region - - - Properties - - -

    public string Code { get; }

    public MarketSector Sector { get; }

    #endregion

    #region - - - Methods - - -

    // Resolve a wire/DB ticker string back to its typed identity (ordinal, case-sensitive —
    // ticker codes are exact). The boundary where raw strings become symbols.
    public static bool TryFromCode(string? code, out TradingSymbol symbol)
    {
        if (code is not null && s_ByCode.TryGetValue(code, out symbol!))
            return true;

        symbol = null!;
        return false;
    }

    public override string ToString() => this.Code;

    #endregion
}
