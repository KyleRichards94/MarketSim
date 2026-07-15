import type {ActiveShockView} from "@/types/Sessions/MarketTick.ts";

// The mockup's dashed news pill: direction arrow + headline, with the live shock metadata
// underneath. Shared by the grid cards and the trading modal header; Phase 3 expands this
// into the full article view.
export function ShockBadge({shock}: { shock: ActiveShockView }) {
    const bullish = shock.direction === "Bullish";
    const remainingMinutes = Math.round(shock.remainingSeconds / 60);

    return (
        <div className={`ml-shock-badge ${bullish ? "up" : "down"}`}>
            <div>{bullish ? "▲" : "▼"} {shock.headline}</div>
            <div className="shock-meta">
                {(shock.magnitude * 100).toFixed(0)}% · {remainingMinutes}m left
            </div>
        </div>
    );
}
