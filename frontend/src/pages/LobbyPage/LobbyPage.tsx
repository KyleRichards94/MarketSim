import {useEffect, useState} from "react";
import {Link, useNavigate} from "react-router-dom";
import {useAuth} from "@/components/layout/Auth/AuthProvider.tsx";
import {BackplateUrl, GetDefinitions, GetLeaderboard} from "@/lib/api/GameTypes/GameTypesApi.ts";
import type {LeaderboardEntry} from "@/types/GameTypes/Leaderboard.ts";
import {StartSession} from "@/lib/api/Sessions/StartSession.ts";
import {apiErrorMessages} from "@/lib/api/MarketSimApiAccess.ts";
import {ErrorList} from "@/components/layout/Form/ErrorList.tsx";
import type {SessionDefinition} from "@/types/GameTypes/SessionDefinition.ts";

// The game lobby: browse published game-types and start a private run of one. Not a
// multiplayer lobby — every Play is a fresh session (or a rejoin of the caller's own run).
export function LobbyPage() {
    const navigate = useNavigate();
    const {accessToken} = useAuth();
    const [definitions, setDefinitions] = useState<SessionDefinition[] | null>(null);
    const [joinInput, setJoinInput] = useState("");
    const [busyId, setBusyId] = useState<string | null>(null);
    const [errors, setErrors] = useState<string[]>([]);

    useEffect(() => {
        GetDefinitions().then((result) => {
            if (result.ok) setDefinitions(result.data.definitions);
            else setErrors(apiErrorMessages(result.error));
        });
    }, []);

    async function play(definitionId?: string) {
        if (busyId !== null) return;
        setBusyId(definitionId ?? "free-play");
        try {
            const result = await StartSession(definitionId);
            if (result.ok) {
                navigate("/main", {state: {
                    sessionId: result.data.rejoinSessionId ?? result.data.sessionID,
                    resumed: result.data.rejoinSessionId !== null,
                    // Only published challenge cards pass an id — free play has no board.
                    definitionId: definitionId ?? null,
                }});
            } else {
                setErrors(apiErrorMessages(result.error));
            }
        } finally {
            setBusyId(null);
        }
    }

    return (
        <main className="agb-list p-4">
            <div className="d-flex align-items-center justify-content-between flex-wrap gap-2">
                <h1 className="ml-brand mb-0">Play</h1>
                {!accessToken && <Link className="ml-btn-outline" to="/login">Sign in to play</Link>}
            </div>

            <ErrorList errors={errors}/>
            {!definitions && errors.length === 0 && <p className="ml-hint mt-3">Loading…</p>}

            <div className="row g-3 mt-1">
                {definitions?.map((definition) => (
                    <div className="col-md-4" key={definition.id}>
                        <GameTypeCard definition={definition} canPlay={accessToken !== null}
                                      busy={busyId === definition.id} onPlay={() => play(definition.id)}/>
                    </div>
                ))}
                <div className="col-md-4">
                    <div className="ml-card h-100 d-flex flex-column">
                        <div className="agb-card-backplate ml-placeholder"/>
                        <span className="ml-symbol">Free Play</span>
                        <p className="ml-news-body mt-1 mb-2 flex-grow-1">
                            An open sandbox — random market, your pacing, no clock.
                        </p>
                        <button className="ml-btn-cta" disabled={busyId !== null}
                                onClick={() => play()}>
                            {busyId === "free-play" ? "Starting…" : "Play"}
                        </button>
                    </div>
                </div>
            </div>

            <div className="d-flex gap-2 align-items-center flex-wrap mt-4">
                <span className="ml-hint">Have a session id?</span>
                <input className="ml-input-dashed" type="text" placeholder="Session id..."
                       value={joinInput} onChange={(event) => setJoinInput(event.currentTarget.value)}/>
                <button className="ml-btn-outline" disabled={joinInput.trim() === ""}
                        onClick={() => navigate("/main", {state: {sessionId: joinInput.trim()}})}>
                    Join
                </button>
            </div>
        </main>
    );
}

function GameTypeCard({definition, canPlay, busy, onPlay}: {
    definition: SessionDefinition;
    canPlay: boolean;
    busy: boolean;
    onPlay: () => void;
}) {
    // Pre-policy rows carry 0s for cash/buys (the run resolver applies defaults at start).
    const chips = [
        definition.seedPolicy === "Fixed" ? "seeded challenge" : "random market",
        definition.tickBudget !== null ? `${definition.tickBudget.toLocaleString()} ticks` : "endless",
        definition.newsMode === "None" ? "no news"
            : definition.newsMode === "TurnBased" ? "news waves"
            : "live news",
        ...(definition.startingCash > 0 ? [`$${definition.startingCash.toLocaleString()} start`] : []),
        ...(definition.maxTradesPerRun > 0 ? [`${definition.maxTradesPerRun.toLocaleString()} buys`] : []),
    ];

    return (
        <div className="ml-card h-100 d-flex flex-column">
            {definition.backplateImageRef
                ? <img className="agb-card-backplate" src={BackplateUrl(definition.backplateImageRef)} alt=""/>
                : <div className="agb-card-backplate ml-placeholder"/>}
            <span className="ml-symbol">{definition.name}</span>
            <p className="ml-news-body mt-1 mb-2 flex-grow-1">{definition.description}</p>
            <div className="ml-quote-row mb-2"><span>{chips.join(" · ")}</span></div>
            {definition.baselineDigest && (
                <div className="ml-hint mb-2" title={definition.baselineDigest}>
                    verified run #{definition.baselineDigest.slice(0, 8)}
                </div>
            )}
            {definition.baselineDigest && <LeaderboardPanel definitionId={definition.id}/>}
            <button className="ml-btn-cta" disabled={!canPlay || busy} onClick={onPlay}
                    title={canPlay ? undefined : "Sign in to play"}>
                {busy ? "Starting…" : "Play"}
            </button>
        </div>
    );
}

// Collapsed by default; fetched once on first open. Only published game-types carry a board.
function LeaderboardPanel({definitionId}: { definitionId: string }) {
    const [entries, setEntries] = useState<LeaderboardEntry[] | null>(null);
    const [open, setOpen] = useState(false);

    function toggle() {
        setOpen(previous => !previous);
        if (entries === null)
            GetLeaderboard(definitionId).then(result => setEntries(result.ok ? result.data.entries : []));
    }

    return (
        <div className="mb-2">
            <button className="ml-btn-outline btn-sm" onClick={toggle}>
                {open ? "Hide leaderboard" : "Leaderboard"}
            </button>
            {open && (
                entries === null ? <div className="ml-hint mt-1">Loading…</div>
                : entries.length === 0 ? <div className="ml-hint mt-1">No finished runs yet — set the first score.</div>
                : <div className="mt-1">
                    {entries.slice(0, 5).map((entry, rank) => (
                        <div className="ml-quote-row" key={entry.userId}>
                            <span>#{rank + 1} {entry.userName}</span>
                            <span>{entry.finalEquity.toLocaleString(undefined, {style: "currency", currency: "USD", maximumFractionDigits: 0})}</span>
                        </div>
                    ))}
                </div>
            )}
        </div>
    );
}
