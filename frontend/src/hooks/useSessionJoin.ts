import {useState} from "react";
import {StartSession} from "@/lib/api/Sessions/StartSession.ts";
import {JoinSession} from "@/lib/api/Sessions/JoinSession.ts";
import {apiErrorMessages} from "@/lib/api/MarketSimApiAccess.ts";

export function useSessionJoin(initialSessionId: string | null = null) {
    const [activeSessionId, setActiveSessionId] = useState<string | null>(initialSessionId);
    const [joinInput, setJoinInput] = useState("");
    const [errors, setErrors] = useState<string[]>([]);
    const [sessionBusy, setSessionBusy] = useState<"start" | "join" | null>(null);

    async function startSession() {
        if (sessionBusy !== null) return;
        setSessionBusy("start");
        try {
            const result = await StartSession();
            if (result.ok) {
                setErrors([]);
                setActiveSessionId(result.data.rejoinSessionId ?? result.data.sessionID);
            } else {
                console.error(result.error);
                setErrors(apiErrorMessages(result.error));
            }
        } finally {
            setSessionBusy(null);
        }
    }

    async function joinSession() {
        if (sessionBusy !== null || joinInput.trim() === "") return;
        setSessionBusy("join");
        try {
            const result = await JoinSession(joinInput);
            if (result.ok) {
                setErrors([]);
                setActiveSessionId(result.data.sessionID);
            } else {
                console.error(result.error);
                setErrors(apiErrorMessages(result.error));
            }
        } finally {
            setSessionBusy(null);
        }
    }

    return {
        activeSessionId,
        joinInput,
        setJoinInput,
        errors,
        sessionBusy,
        startSession,
        joinSession,
    };
}
