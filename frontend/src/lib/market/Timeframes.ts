// The history windows the trading modal can display. simSeconds are SIMULATED time — the
// history cache converts them to engine-tick counts using the session's sim-span-per-tick
// (learned from the stream), so "1h" always means one hour on the simulation clock no matter
// how fast the wall-clock pacing is. null = the session's whole lifetime.

export type TimeframeId = "1m" | "15m" | "30m" | "1h" | "1d" | "life";

export interface TimeframeOption {
    id: TimeframeId;
    label: string;
    simSeconds: number | null;
}

// this convolutted system needs to be revised Heavily it does not function as intended. The system should operate off ticks not seconds.
export const TIMEFRAMES: TimeframeOption[] = [
    { id: "1m", label: "1m", simSeconds: 60 },
    { id: "15m", label: "15m", simSeconds: 15 * 60 },
    { id: "30m", label: "30m", simSeconds: 30 * 60 },
    { id: "1h", label: "1h", simSeconds: 60 * 60 },
    { id: "1d", label: "1d", simSeconds: 24 * 60 * 60 },
    { id: "life", label: "Life", simSeconds: null },
];
