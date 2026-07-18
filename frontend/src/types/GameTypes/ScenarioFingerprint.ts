// The Preview/Publish result (ScenarioFingerprintResponse). baselineDigest/catalogueHash are null
// when the game isn't a bounded fixed-seed scenario; openingTape is the sample opening market.
export type ScenarioFingerprint = {
    definitionId: string;
    persisted: boolean;
    resolvedSeed: number;
    catalogueHash: number | null;
    baselineDigest: string | null;
    openingTape: OpeningQuote[];
};

export type OpeningQuote = {
    symbol: string;
    sector: string;
    lastPrice: number;
};
