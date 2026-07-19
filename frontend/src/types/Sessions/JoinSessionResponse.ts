import type { NewsMode } from "./NewsMode";

export type JoinSessionResponse = {
    sessionID: string,
    startedAt: string,
    seed: number,
    simStartTime: string,
    simSpanPerTickSeconds: number,
    tickRateMs: number,
    tickRateLocked: boolean,
    tickBudget: number | null,
    startingCash: number,
    maxTradesPerRun: number,
    universeSymbolsJson: string | null,
    newsMode: NewsMode,
    newsSpawnIntervalTicks: number | null,
}
