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
    /** When set, the caller should reconnect to this session instead of treating it as a new run. */
    rejoinSessionId: string | null,
    universeSymbolsJson: string | null,
    newsMode: NewsMode,
    newsSpawnIntervalTicks: number | null,
}
