import type {PillOption} from "@/components/ui/PillGroup.tsx";

// How price movement is drawn — shared by the grid cards and the trading modal so both
// toggles offer the same vocabulary.
export type ChartMode = "line" | "candles";

export const CHART_MODE_OPTIONS: ReadonlyArray<PillOption<ChartMode>> = [
    {value: "line", label: "Line"},
    {value: "candles", label: "Candles"},
];
