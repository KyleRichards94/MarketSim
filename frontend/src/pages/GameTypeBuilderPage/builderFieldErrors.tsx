import type {ReactNode} from "react";
import {ListErrors} from "@/components/layout/Form/ListErrors.tsx";
import type {ErrorResponse} from "@/lib/api/MarketSimApiAccess.ts";
import {apiErrorMessages} from "@/lib/api/MarketSimApiAccess.ts";

// FluentValidation property names as they appear in ProblemDetails error strings.
export type BuilderFieldKey =
    | "Name"
    | "Description"
    | "FixedSeed"
    | "SimSpan"
    | "StartingCash"
    | "MaxTrades"
    | "TickRate"
    | "TickBudget"
    | "SimStart"
    | "NewsMode"
    | "NewsSpawnInterval"
    | "TicksPerTurn"
    | "StoriesPerWave"
    | "ActionWindowMode"
    | "ActionWindowSeconds"
    | "Universe";

const BUILDER_FIELD_MATCHERS: Record<BuilderFieldKey, readonly string[]> = {
    Name: ["'Name'", " Name "],
    Description: ["'Description'", " Description "],
    FixedSeed: ["'FixedSeed'", " Fixed Seed ", "Fixed Seed"],
    SimSpan: ["'SimSpanPerTickSeconds'", " SimSpan ", "SimSpanPerTick"],
    StartingCash: ["'StartingCash'", " StartingCash ", "Starting Cash"],
    MaxTrades: ["'MaxTradesPerRun'", " MaxTrades ", "Max Trades Per Run"],
    TickRate: ["'TickRateMs'", " TickRate ", "TickRateMs"],
    TickBudget: ["'TickBudget'", " TickBudget "],
    SimStart: ["'SimStartTime'", " SimStart ", "SimStartTime"],
    NewsMode: ["'NewsMode'", " NewsMode "],
    NewsSpawnInterval: ["'NewsSpawnIntervalTicks'", " NewsSpawnInterval ", "NewsSpawnIntervalTicks"],
    TicksPerTurn: ["'TicksPerTurn'", " TicksPerTurn "],
    StoriesPerWave: ["'StoriesPerWave'", " StoriesPerWave "],
    ActionWindowMode: ["'ActionWindowMode'", " ActionWindowMode "],
    ActionWindowSeconds: ["'ActionWindowSeconds'", " ActionWindowSeconds "],
    Universe: ["'UniverseSymbols'", " Universe ", "UniverseSymbols"],
};

function matchesBuilderField(message: string, field: BuilderFieldKey): boolean {
    return BUILDER_FIELD_MATCHERS[field].some((token) => message.includes(token));
}

export function builderFieldErrors(error: ErrorResponse | null, field: BuilderFieldKey): ReactNode {
    if (!error) return null;
    return <ListErrors errors={apiErrorMessages(error)} filter={(message) => matchesBuilderField(message, field)}/>;
}
