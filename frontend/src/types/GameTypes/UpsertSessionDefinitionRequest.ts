import type {DurationPolicy, SeedPolicy, TickRatePolicy} from "@/types/GameTypes/SessionDefinition.ts";

// The create/update body (UpsertSessionDefinitionBody). Policy-dependent fields are null when
// their policy isn't selected; universeSymbols is null/omitted for the full static grid.
export type UpsertSessionDefinitionRequest = {
    name: string;
    description: string;
    seedPolicy: SeedPolicy;
    fixedSeed: number | null;
    simSpanPerTickSeconds: number;
    tickRatePolicy: TickRatePolicy;
    tickRateMs: number;
    durationPolicy: DurationPolicy;
    tickBudget: number | null;
    simStartTime: string | null;
    universeSymbols: string[] | null;
};
