// Chart zoom levels for the trading modal. Each option fixes how many engine ticks are folded
// into one candle/line point — finer options near the bottom, Life at 100 ticks per candle.

export type TimeframeId = "1m" | "15m" | "30m" | "1h" | "1d" | "life";

export interface TimeframeOption {
    id: TimeframeId;
    label: string;
    ticksPerCandle: number;
}

// Even steps from 20 → 100 across the six zoom levels (Δ16 between each).
export const TIMEFRAMES: TimeframeOption[] = [
    { id: "1m", label: "1m", ticksPerCandle: 20 },
    { id: "15m", label: "15m", ticksPerCandle: 36 },
    { id: "30m", label: "30m", ticksPerCandle: 52 },
    { id: "1h", label: "1h", ticksPerCandle: 68 },
    { id: "1d", label: "1d", ticksPerCandle: 84 },
    { id: "life", label: "Life", ticksPerCandle: 100 },
];
