import type {PillOption} from "@/components/ui/PillGroup.tsx";

// How price movement is drawn — shared by the grid cards and the trading modal so both
// toggles offer the same vocabulary. Defaults differ on purpose: the grid opens on line
// sparklines for at-a-glance movement; the modal opens on candles for trading detail.
export type ChartMode = "line" | "candles";

export const CHART_MODE_OPTIONS: ReadonlyArray<PillOption<ChartMode>> = [
    {value: "line", label: "Line"},
    {value: "candles", label: "Candles"},
];
