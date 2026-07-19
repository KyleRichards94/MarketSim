import {useEffect, useRef, useState} from "react";
import {TradeSmearBuffer} from "@/lib/market/TradeSmear.ts";
import type {SessionTick, TradeView} from "@/types/Sessions/MarketTick.ts";

// The React face of TradeSmearBuffer: watches the live frame stream for one instrument and
// returns the tape with each frame's prints revealed progressively across the frame interval
// (see TradeSmear.ts for why). Purely presentational — the charts and the history cache never
// see this hook's output.
//
// seedTrades pre-fills the tape at mount / symbol change (the modal opens mid-session and
// should not start blank); it is read once per symbol, not watched.
export function useSmearedTradeTape(
    symbol: string,
    frame: SessionTick | null,
    seedTrades: TradeView[],
): TradeView[] {
    const [tape, setTape] = useState<TradeView[]>(() => [...seedTrades]);
    const bufferRef = useRef<TradeSmearBuffer | null>(null);
    const timersRef = useRef<number[]>([]);
    const seedRef = useRef(seedTrades);

    // Track the latest seed without watching it — it only matters at the moment the buffer
    // (re)builds. Runs before the symbol effect below (declaration order).
    useEffect(() => {
        seedRef.current = seedTrades;
    });

    // A fresh buffer per instrument, seeded so the tape opens populated. The reset lands via
    // a 0-delay timer like every other reveal, keeping all setState out of the effect body.
    useEffect(() => {
        const buffer = new TradeSmearBuffer(seedRef.current);
        bufferRef.current = buffer;

        const resetTimer = window.setTimeout(() => setTape(buffer.snapshot()), 0);
        return () => {
            window.clearTimeout(resetTimer);
            bufferRef.current = null;
        };
    }, [symbol]);

    useEffect(() => {
        const buffer = bufferRef.current;
        if (!buffer || !frame)
            return;

        const instrument = frame.instruments.find(candidate => candidate.symbol === symbol);
        if (!instrument)
            return;

        const revealDelays = buffer.beginFrame(`${symbol}|${frame.simTime}`, instrument.trades, frame.tickRateMs);

        // Delay 0 publishes the frame's flush/instant reveals; the rest walk the smear window.
        const timers = [window.setTimeout(() => setTape(buffer.snapshot()), 0)];
        for (const delayMs of revealDelays)
            timers.push(window.setTimeout(() => {
                if (buffer.revealNext())
                    setTape(buffer.snapshot());
            }, delayMs));

        timersRef.current = timers;
        return () => {
            for (const timer of timersRef.current)
                window.clearTimeout(timer);
            timersRef.current = [];
        };
    }, [frame, symbol]);

    return tape;
}
