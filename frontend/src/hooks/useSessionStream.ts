import {useEffect, useState} from "react";
import * as signalR from "@microsoft/signalr";

// Connects to the session hub and appends every "PriceTick" received. Starting
// as simple as possible: no reconnection/backoff tuning, no buffering limits.
export function useSessionStream(sessionId: string | null) : number[] {
    const [ticks, setTicks] = useState<number[]>([]);

    useEffect(() => {
        if (!sessionId) return;

        setTicks([]);

        const _Connection = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/session")
            .withAutomaticReconnect()
            .build();

        _Connection.on("PriceTick", (value: number) => {
            setTicks(prev => [...prev, value]);
        });

        _Connection.start()
            .then(() => _Connection.invoke("JoinSession", sessionId))
            .catch(console.error);

        return () => {
            _Connection.stop();
        };
    }, [sessionId]);

    return ticks;
}
