import {useEffect, useRef, useState} from "react";
import * as signalR from "@microsoft/signalr";
import type {SessionTick} from "@/types/Sessions/MarketTick.ts";

// Connects to the session hub and exposes the latest session frame plus a setSpeed control.
// The whole session shares one clock, so setSpeed ramps time + volume for every instrument at
// once. Still deliberately simple — no reconnection tuning beyond automatic reconnect.
export interface SessionStreamState {
    tick: SessionTick | null;
    // Rolling recent last-traded prices per ticker symbol, oldest first — feeds the sparklines.
    priceHistory: Record<string, number[]>;
    setSpeed: (level: number) => void;
}

// How many recent ticks each ticker's chart remembers — enough for a dense sparkline or ~30
// four-tick candles.
const MAX_HISTORY_POINTS = 120;

export function useSessionStream(sessionId: string | null): SessionStreamState {
    const [tick, setTick] = useState<SessionTick | null>(null);
    const [priceHistory, setPriceHistory] = useState<Record<string, number[]>>({});
    const connectionRef = useRef<signalR.HubConnection | null>(null);

    useEffect(() => {
        if (!sessionId) return;

        setTick(null);
        setPriceHistory({});

        const _Connection = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/session")
            .withAutomaticReconnect()
            .build();
        connectionRef.current = _Connection;

        _Connection.on("SessionTick", (frame: SessionTick) => {
            setTick(frame);
            setPriceHistory(previous => appendLatestPrices(previous, frame));
        });

        _Connection.start()
            .then(() => _Connection.invoke("JoinSession", sessionId))
            .catch(console.error);

        return () => {
            connectionRef.current = null;
            _Connection.stop();
        };
    }, [sessionId]);

    //Calls Set Speed on the session hub
    function setSpeed(level: number) {
        connectionRef.current?.invoke("SetSpeed", level).catch(console.error);
    }

    return {tick, priceHistory, setSpeed};
}

// Append this frame's last price to each ticker's rolling series, capped to MAX_HISTORY_POINTS.
function appendLatestPrices(previous: Record<string, number[]>, frame: SessionTick): Record<string, number[]> {
    const next: Record<string, number[]> = {};

    for (const instrument of frame.instruments) {
        const existingSeries = previous[instrument.symbol] ?? [];
        next[instrument.symbol] = [...existingSeries, instrument.lastPrice].slice(-MAX_HISTORY_POINTS);
    }

    return next;
}
