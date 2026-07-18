// The read model returned by GET /sessions/definitions (SessionDefinitionBody). Enum-ish fields
// arrive as strings; universeSymbols is [] when the game runs the full static grid.
export type SessionDefinition = {
    id: string;
    name: string;
    description: string;
    seedPolicy: string;
    tickRatePolicy: string;
    tickRateMs: number;
    simSpanPerTickSeconds: number;
    durationPolicy: string;
    tickBudget: number | null;
    baselineDigest: string | null;
    universeSymbols: string[];
    // Cover-art ref (resolve with BackplateUrl); null => no art, render the hatch card.
    backplateImageRef: string | null;
    // News arrival ("OpenRandom" | "None"); null interval => the classic 120-tick cadence.
    newsMode: string;
    newsSpawnIntervalTicks: number | null;
};

export type GetDefinitionsResponse = {
    definitions: SessionDefinition[];
};

// The ADMIN read of one definition. Carries the authoring inputs the public catalogue withholds
// (fixedSeed, simStartTime) so the builder can round-trip an edit without dropping them.
export type SessionDefinitionDetail = {
    id: string;
    name: string;
    description: string;
    seedPolicy: string;
    fixedSeed: number | null;
    simSpanPerTickSeconds: number;
    tickRatePolicy: string;
    tickRateMs: number;
    durationPolicy: string;
    tickBudget: number | null;
    simStartTime: string | null;
    universeSymbols: string[];
    newsMode: string;
    newsSpawnIntervalTicks: number | null;
    backplateImageRef: string | null;
    catalogueHash: number | null;
    baselineDigest: string | null;
    isPublished: boolean;
};

// The policy vocabulary, matching the backend enums (bound by name).
export type SeedPolicy = "RandomPerRun" | "Fixed";
export type TickRatePolicy = "UserControlled" | "Locked";
export type DurationPolicy = "Unbounded" | "TickBudget";
// TurnBased joins once the wave batching + pause pacing exist backend-side.
export type NewsMode = "OpenRandom" | "None";
