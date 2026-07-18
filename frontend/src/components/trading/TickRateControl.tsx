import {useEffect, useState} from "react";
import {SESSION_POLICY_BOUNDS} from "@/lib/market/SessionPolicyBounds.ts";

const {minTickRateMs: MIN_TICK_RATE_MS, maxTickRateMs: MAX_TICK_RATE_MS, tickRateStepMs: TICK_RATE_STEP_MS} =
    SESSION_POLICY_BOUNDS;

// The pacing knob: drag to set the wall-clock milliseconds between market ticks. The slider is
// the user's direct hand on the tick rate; the server clamps it and locked game-types reject it.
// Slider is inverted (right = faster) so it reads like a throttle.
export function TickRateControl({tickRateMs, onChange}: {
    tickRateMs: number;
    onChange: (milliseconds: number) => void;
}) {
    const [pendingRate, setPendingRate] = useState<number | null>(null);
    const displayedRate = pendingRate ?? tickRateMs;

    useEffect(() => {
        setPendingRate(null);
    }, [tickRateMs]);

    function handleSlide(rawValue: number) {
        const rate = MAX_TICK_RATE_MS + MIN_TICK_RATE_MS - rawValue;
        setPendingRate(rate);
        onChange(rate);
    }

    return (
        <span className="ml-chip" title="Wall-clock time between market ticks">
            tick rate
            <input type="range" style={{accentColor: "var(--ml-tropical-teal)"}}
                   min={MIN_TICK_RATE_MS} max={MAX_TICK_RATE_MS} step={TICK_RATE_STEP_MS}
                   value={MAX_TICK_RATE_MS + MIN_TICK_RATE_MS - displayedRate}
                   onChange={(event) => handleSlide(Number(event.currentTarget.value))}/>
            <span className="font-monospace">{displayedRate}ms</span>
        </span>
    );
}
