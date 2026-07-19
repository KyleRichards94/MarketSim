import {useEffect, useMemo, useRef, useState} from "react";
import {SessionTradeSmear, type SmearFrameView} from "@/lib/market/TradeSmear.ts";
import type {SessionHistoryCache} from "@/lib/market/PriceHistoryCache.ts";
import type {SessionTick, TradeView} from "@/types/Sessions/MarketTick.ts";

// The React face of SessionTradeSmear: one smear engine for the whole session, advanced on a
// shared batch clock so every tape and forming candle moves in step. Consumers hold the
// returned accessor object — its identity changes once per reveal batch, which is the
// re-render signal (a handful of renders per frame, never one per print).
//
// Purely presentational: the history cache and the chart components never see this hook.
export interface SessionSmear {
    tapeFor: (symbol: string) => TradeView[];
    frameViewFor: (symbol: string) => SmearFrameView | null;
}

export function useSessionSmear(frame: SessionTick | null, history: SessionHistoryCache): SessionSmear {
    const [revealVersion, setRevealVersion] = useState(0);
    const engineRef = useRef<SessionTradeSmear | null>(null);
    const historyRef = useRef(history);

    // Track the cache without watching it — it only seeds tapes at first sight of a symbol.
    useEffect(() => {
        historyRef.current = history;
    });

    // A fresh engine whenever the session's history cache is replaced (new session = new cache).
    useEffect(() => {
        engineRef.current = new SessionTradeSmear(symbol => historyRef.current.recentTrades(symbol));
        return () => {
            engineRef.current = null;
        };
    }, [history]);

    useEffect(() => {
        const engine = engineRef.current;
        if (!engine || !frame)
            return;

        const revealDelays = engine.ingestFrame(frame);

        // Delay 0 publishes the frame's flush (and the instant path); the rest walk the
        // smear window, each advancing every instrument to the same revealed fraction.
        const batchCount = revealDelays.length;
        const timers = [window.setTimeout(() => setRevealVersion(version => version + 1), 0)];
        revealDelays.forEach((delayMs, batchIndex) => {
            timers.push(window.setTimeout(() => {
                engine.revealFraction((batchIndex + 1) / batchCount);
                setRevealVersion(version => version + 1);
            }, delayMs));
        });

        return () => {
            for (const timer of timers)
                window.clearTimeout(timer);
        };
    }, [frame]);

    return useMemo(() => ({
        tapeFor: (symbol: string) => engineRef.current?.tapeFor(symbol) ?? [],
        frameViewFor: (symbol: string) => engineRef.current?.frameViewFor(symbol) ?? null,
        // revealVersion is the dependency ON PURPOSE: each batch mints a new accessor
        // identity, which is what tells consumers to re-read the engine.
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }), [revealVersion]);
}
