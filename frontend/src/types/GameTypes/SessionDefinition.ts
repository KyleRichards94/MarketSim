// The policy vocabulary, matching the backend enums (bound by name).
export type SeedPolicy = "RandomPerRun" | "Fixed";
export type TickRatePolicy = "UserControlled" | "Locked";
export type DurationPolicy = "Unbounded" | "TickBudget";
export type NewsMode = "OpenRandom" | "None" | "TurnBased";
export type ActionWindowMode = "PlayerPaced" | "Timed";

// The read model returned by GET /sessions/definitions (SessionDefinitionBody).
// universeSymbols is [] when the game runs the full static grid.
export type SessionDefinition = {
    id: string;
    name: string;
    description: string;
    seedPolicy: SeedPolicy;
    tickRatePolicy: TickRatePolicy;
    tickRateMs: number;
    simSpanPerTickSeconds: number;
    // Player-layer knobs: opening bankroll and completed-trade cap per run.
    startingCash: number;
    maxTradesPerRun: number;
    durationPolicy: DurationPolicy;
    tickBudget: number | null;
    baselineDigest: string | null;
    universeSymbols: string[];
    // Cover-art ref (resolve with BackplateUrl); null => no art, render the hatch card.
    backplateImageRef: string | null;
    // News arrival; null interval => the classic 120-tick cadence.
    newsMode: NewsMode;
    newsSpawnIntervalTicks: number | null;
    ticksPerTurn: number | null;
    storiesPerWave: number | null;
    actionWindowMode: ActionWindowMode | null;
    actionWindowSeconds: number | null;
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
    seedPolicy: SeedPolicy;
    fixedSeed: number | null;
    simSpanPerTickSeconds: number;
    startingCash: number;
    maxTradesPerRun: number;
    tickRatePolicy: TickRatePolicy;
    tickRateMs: number;
    durationPolicy: DurationPolicy;
    tickBudget: number | null;
    simStartTime: string | null;
    universeSymbols: string[];
    newsMode: NewsMode;
    newsSpawnIntervalTicks: number | null;
    ticksPerTurn: number | null;
    storiesPerWave: number | null;
    actionWindowMode: ActionWindowMode | null;
    actionWindowSeconds: number | null;
    backplateImageRef: string | null;
    catalogueHash: number | null;
    baselineDigest: string | null;
    isPublished: boolean;
};
