import type {
    ActionWindowMode,
    DurationPolicy,
    NewsMode,
    SeedPolicy,
    SessionDefinitionDetail,
    TickRatePolicy,
} from "@/types/GameTypes/SessionDefinition.ts";

export type FormState = {
    name: string;
    description: string;
    seedPolicy: SeedPolicy;
    fixedSeed: string;
    simSpanPerTickSeconds: number;
    startingCash: number;
    maxTradesPerRun: number;
    tickRatePolicy: TickRatePolicy;
    tickRateMs: number;
    durationPolicy: DurationPolicy;
    tickBudget: string;
    simStartTime: string;
    universeSymbols: string[];
    newsMode: NewsMode;
    newsSpawnIntervalTicks: string;
    ticksPerTurn: string;
    storiesPerWave: string;
    actionWindowMode: ActionWindowMode;
    actionWindowSeconds: string;
};

// The empty draft a fresh builder opens on. Defaults mirror the "Free Play" shape — a random,
// unbounded, user-paced sandbox — which the admin then shapes into a challenge.
export const BLANK_FORM: FormState = {
    name: "",
    description: "",
    seedPolicy: "RandomPerRun",
    fixedSeed: "",
    simSpanPerTickSeconds: 1,
    startingCash: 1_000_000,
    maxTradesPerRun: 10_000,
    tickRatePolicy: "UserControlled",
    tickRateMs: 500,
    durationPolicy: "Unbounded",
    tickBudget: "",
    simStartTime: "",
    universeSymbols: [],
    newsMode: "OpenRandom",
    newsSpawnIntervalTicks: "",
    ticksPerTurn: "60",
    storiesPerWave: "3",
    actionWindowMode: "PlayerPaced",
    actionWindowSeconds: "30",
};

export function detailToFormState(definition: SessionDefinitionDetail): FormState {
    return {
        name: definition.name,
        description: definition.description,
        seedPolicy: definition.seedPolicy,
        fixedSeed: definition.fixedSeed?.toString() ?? "",
        simSpanPerTickSeconds: definition.simSpanPerTickSeconds,
        startingCash: definition.startingCash,
        maxTradesPerRun: definition.maxTradesPerRun,
        tickRatePolicy: definition.tickRatePolicy,
        tickRateMs: definition.tickRateMs,
        durationPolicy: definition.durationPolicy,
        tickBudget: definition.tickBudget?.toString() ?? "",
        // <input type="datetime-local"> wants exactly "YYYY-MM-DDTHH:mm".
        simStartTime: definition.simStartTime?.slice(0, 16) ?? "",
        universeSymbols: definition.universeSymbols,
        newsMode: definition.newsMode,
        newsSpawnIntervalTicks: definition.newsSpawnIntervalTicks?.toString() ?? "",
        ticksPerTurn: definition.ticksPerTurn?.toString() ?? "60",
        storiesPerWave: definition.storiesPerWave?.toString() ?? "3",
        actionWindowMode: definition.actionWindowMode ?? "PlayerPaced",
        actionWindowSeconds: definition.actionWindowSeconds?.toString() ?? "30",
    };
}
