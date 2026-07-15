import type {SessionLoadProgress} from "@/types/Sessions/MarketTick.ts";

// The pre-game loading view: while the server fast-tracks the warm-up ticks it broadcasts
// staged progress beats, and this panel plays them as a bar with the stage callouts
// ("Waking the bot trading desks…"). Purely presentational — one progress beat in, one bar out.
export function SessionLoadingPanel({progress}: { progress: SessionLoadProgress }) {
    return (
        <div className="ml-loading-panel">
            <div className="ml-loading-stage">{progress.stage}</div>
            <div className="ml-progress-track">
                <div className="ml-progress-fill" style={{width: `${progress.percent}%`}}/>
            </div>
            <div className="ml-loading-meta">
                <span>{progress.percent}%</span>
                <span className="font-monospace">
                    tick {progress.ticksCompleted.toLocaleString()} / {progress.totalTicks.toLocaleString()}
                </span>
            </div>
        </div>
    );
}
