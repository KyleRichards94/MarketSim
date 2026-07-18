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
};

export type GetDefinitionsResponse = {
    definitions: SessionDefinition[];
};

// The policy vocabulary, matching the backend enums (bound by name).
export type SeedPolicy = "RandomPerRun" | "Fixed";
export type TickRatePolicy = "UserControlled" | "Locked";
export type DurationPolicy = "Unbounded" | "TickBudget";
