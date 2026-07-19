import type { NewsMode } from "./NewsMode";

export type StartSessionResponse = {
    sessionID: string,
    startedAt: string,
    definitionID: string | null,
    definitionName: string,
    tickRateMs: number,
    tickRateLocked: boolean,
    tickBudget: number | null,
    startingCash: number,
    maxTradesPerRun: number,
    universeSymbolsJson: string | null,
    newsMode: NewsMode,
    newsSpawnIntervalTicks: number | null,
}
