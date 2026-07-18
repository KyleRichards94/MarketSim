import {SessionLoadingPanel} from "@/components/ui/SessionLoadingPanel.tsx";
import type {SessionLoadProgress, SessionTick} from "@/types/Sessions/MarketTick.ts";

export type SessionStreamPhase = "idle" | "connecting" | "loading" | "reconnecting" | "live" | "error";

export function deriveSessionStreamPhase(props: {
    sessionId: string | null;
    tick: SessionTick | null;
    loadProgress: SessionLoadProgress | null;
    connectionError: string | null;
    isReconnecting: boolean;
}): SessionStreamPhase {
    if (!props.sessionId) return "idle";
    if (props.tick) return "live";
    if (props.connectionError) return "error";
    if (props.isReconnecting) return "reconnecting";
    if (props.loadProgress) return "loading";
    return "connecting";
}

// Pre-live stream states: connecting, warm-up progress, and reconnect attempts.
export function SessionStreamGate({phase, loadProgress}: {
    phase: SessionStreamPhase;
    loadProgress: SessionLoadProgress | null;
}) {
    switch (phase) {
        case "idle":
        case "live":
        case "error":
            return null;
        case "reconnecting":
            return <p className="ml-hint mt-3">Reconnecting…</p>;
        case "loading":
            return loadProgress
                ? <SessionLoadingPanel progress={loadProgress}/>
                : <p className="ml-hint mt-3">Connecting…</p>;
        case "connecting":
            return <p className="ml-hint mt-3">Connecting…</p>;
    }
}
