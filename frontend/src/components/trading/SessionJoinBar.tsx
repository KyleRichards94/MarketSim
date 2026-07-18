export function SessionJoinBar({joinInput, sessionBusy, activeSessionId, onJoinInputChange, onStart, onJoin}: {
    joinInput: string;
    sessionBusy: "start" | "join" | null;
    activeSessionId: string | null;
    onJoinInputChange: (value: string) => void;
    onStart: () => void;
    onJoin: () => void;
}) {
    return (
        <div className="d-flex gap-2 align-items-center flex-wrap">
            <button className="ml-btn-cta" onClick={onStart} disabled={sessionBusy !== null}>
                {sessionBusy === "start" ? "Starting…" : "+ Start Session"}
            </button>
            <input className="ml-input-dashed" type="text" placeholder="Session id..."
                   value={joinInput} disabled={sessionBusy !== null}
                   onChange={(event) => onJoinInputChange(event.currentTarget.value)}/>
            <button className="ml-btn-outline" onClick={onJoin}
                    disabled={sessionBusy !== null || joinInput.trim() === ""}>
                {sessionBusy === "join" ? "Joining…" : "Join"}
            </button>
            {activeSessionId
                ? <span className="ml-hint">Session: {activeSessionId}</span>
                : <span className="ml-hint">click any card → trading view</span>}
        </div>
    );
}
