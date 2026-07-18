// The static tradable grid, mirrored from the backend TradingSymbol / MarketSector smart enums
// (4 sectors x 3 stocks, in grid order). v1 of the asset-pool board composes a universe by
// selecting from these; admin-defined custom tickers are a later ticket. Order here is display
// order only — the authored order in a definition's universe is what feeds determinism.
export type CatalogueSymbol = { code: string; sector: string };

export const MARKET_SECTORS = ["Tech", "Infrastructure", "Commodities", "Social"] as const;

export const SYMBOL_CATALOGUE: CatalogueSymbol[] = [
    { code: "NOVA", sector: "Tech" },
    { code: "BYTE", sector: "Tech" },
    { code: "QBIT", sector: "Tech" },
    { code: "GRID", sector: "Infrastructure" },
    { code: "FLOW", sector: "Infrastructure" },
    { code: "VOLT", sector: "Infrastructure" },
    { code: "ORE", sector: "Commodities" },
    { code: "CRUD", sector: "Commodities" },
    { code: "GRLN", sector: "Commodities" },
    { code: "FEED", sector: "Social" },
    { code: "PING", sector: "Social" },
    { code: "WAVE", sector: "Social" },
];

export function symbolsInSector(sector: string): CatalogueSymbol[] {
    return SYMBOL_CATALOGUE.filter((symbol) => symbol.sector === sector);
}

export function sectorOf(code: string): string | undefined {
    return SYMBOL_CATALOGUE.find((symbol) => symbol.code === code)?.sector;
}
