import {useEffect, useState} from "react";
import {Link, useNavigate} from "react-router-dom";
import {useAuth} from "@/components/layout/Auth/AuthProvider.tsx";
import {BackplateUrl, GetDefinitions, GetLeaderboard} from "@/lib/api/GameTypes/GameTypesApi.ts";
import type {LeaderboardEntry, LeaderboardResponse} from "@/types/GameTypes/Leaderboard.ts";
import {StartSession} from "@/lib/api/Sessions/StartSession.ts";
import {apiErrorMessages} from "@/lib/api/MarketSimApiAccess.ts";
import {ErrorList} from "@/components/layout/Form/ErrorList.tsx";
import type {SessionDefinition} from "@/types/GameTypes/SessionDefinition.ts";
import "./lobby.css";

// The game lobby: browse published game-types and start a private run of one. A featured
// challenge headlines; the rest follow as a grid. Every card carries its live leaderboard so
// the competitive stakes are always on screen. Not a multiplayer lobby — each Play is a fresh
// session (or a rejoin of the caller's own run).

// A board is absent from the map (undefined) until fetched, "empty" when the game-type has no
// finished runs yet, or the response once it lands.
type BoardState = LeaderboardResponse | "empty";

export function LobbyPage() {
    const navigate = useNavigate();
    const {accessToken} = useAuth();
    const [definitions, setDefinitions] = useState<SessionDefinition[] | null>(null);
    const [boards, setBoards] = useState<Record<string, BoardState>>({});
    const [joinInput, setJoinInput] = useState("");
    const [busyId, setBusyId] = useState<string | null>(null);
    const [errors, setErrors] = useState<string[]>([]);

    useEffect(() => {
        GetDefinitions().then((result) => {
            if (result.ok) setDefinitions(result.data.definitions);
            else setErrors(apiErrorMessages(result.error));
        });
    }, []);

    // Pull every published game-type's board up front so each card can show it inline — no
    // click-to-reveal. Only published rows (baselineDigest set) carry a leaderboard. A board
    // absent from the map reads as "loading" until its fetch resolves.
    useEffect(() => {
        if (!definitions) return;
        for (const definition of definitions.filter((candidate) => candidate.baselineDigest)) {
            GetLeaderboard(definition.id).then((result) => {
                const board: BoardState = result.ok && result.data.entries.length > 0 ? result.data : "empty";
                setBoards((previous) => ({...previous, [definition.id]: board}));
            });
        }
    }, [definitions]);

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

    // The featured slot: the first published (ranked) challenge is the marquee; if nothing is
    // published yet, headline the first draft so the page still leads with something.
    const featured = definitions?.find((definition) => definition.baselineDigest) ?? definitions?.[0] ?? null;
    const rest = definitions?.filter((definition) => definition !== featured) ?? [];
    const rankedCount = definitions?.filter((definition) => definition.baselineDigest).length ?? 0;
    const traderCount = Object.values(boards).reduce(
        (sum, board) => sum + (typeof board === "object" ? board.totalParticipants : 0), 0);

    return (
        <main className="lobby-page">
            <div className="lobby-head">
                <div>
                    <p className="lobby-eyebrow">MarketLab · Trading Floor</p>
                    <h1 className="lobby-title">Pick your challenge</h1>
                    <p className="lobby-subtitle">
                        Live order books, stateful bots and breaking news — pick a scenario, post a score,
                        climb the board.
                    </p>
                </div>
                <div className="lobby-metrics">
                    <div className="lobby-metric">
                        <span className="lobby-metric-value">{definitions ? definitions.length : "—"}</span>
                        <span className="lobby-metric-label">Modes</span>
                    </div>
                    <div className="lobby-metric">
                        <span className="lobby-metric-value">{rankedCount || "—"}</span>
                        <span className="lobby-metric-label">Ranked</span>
                    </div>
                    <div className="lobby-metric">
                        <span className="lobby-metric-value">{traderCount || "—"}</span>
                        <span className="lobby-metric-label">Traders</span>
                    </div>
                </div>
            </div>

            {!accessToken && (
                <div className="d-flex align-items-center gap-2 mt-2">
                    <span className="ml-hint">Sign in to save scores and join the leaderboards.</span>
                    <Link className="ml-btn-outline btn-sm" to="/login">Sign in</Link>
                </div>
            )}

            <ErrorList errors={errors}/>
            {!definitions && errors.length === 0 && <p className="ml-hint mt-3">Loading challenges…</p>}

            {featured && (
                <FeaturedGame definition={featured} board={boards[featured.id]}
                              canPlay={accessToken !== null} busy={busyId === featured.id}
                              onPlay={() => play(featured.id)}/>
            )}

            {(rest.length > 0 || definitions) && (
                <div className="lobby-section-label">More ways to play</div>
            )}

            <div className="lobby-grid">
                {rest.map((definition) => (
                    <GameCard key={definition.id} definition={definition} board={boards[definition.id]}
                              canPlay={accessToken !== null} busy={busyId === definition.id}
                              onPlay={() => play(definition.id)}/>
                ))}
                <FreePlayCard busy={busyId === "free-play"} anyBusy={busyId !== null} onPlay={() => play()}/>
            </div>

            <div className="lobby-join">
                <span className="lobby-join-label">Rejoin a run</span>
                <input className="ml-input-dashed" type="text" placeholder="Session id…"
                       value={joinInput} onChange={(event) => setJoinInput(event.currentTarget.value)}/>
                <button className="ml-btn-outline" disabled={joinInput.trim() === ""}
                        onClick={() => navigate("/main", {state: {sessionId: joinInput.trim()}})}>
                    Join
                </button>
            </div>
        </main>
    );
}

// --- The marquee challenge --------------------------------------------------

function FeaturedGame({definition, board, canPlay, busy, onPlay}: {
    definition: SessionDefinition;
    board: BoardState | undefined;
    canPlay: boolean;
    busy: boolean;
    onPlay: () => void;
}) {
    const bannerStyle = definition.backplateImageRef
        ? {backgroundImage: `url(${BackplateUrl(definition.backplateImageRef)})`}
        : undefined;

    return (
        <section className="lobby-featured">
            <div className={`lobby-featured-banner${definition.backplateImageRef ? "" : " no-art"}`}
                 style={bannerStyle}>
                <span className="lobby-featured-flag"><span className="lobby-flag-pulse"/> Featured challenge</span>
                <div className="lobby-featured-heading">
                    <h2 className="lobby-featured-name">{definition.name}</h2>
                    <p className="lobby-featured-tagline">{definition.description}</p>
                </div>
            </div>
            <div className="lobby-featured-body">
                <div className="lobby-featured-detail">
                    <ReadoutGrid definition={definition}/>
                    <div className="lobby-featured-cta-row">
                        <button className="ml-btn-cta lobby-play" disabled={!canPlay || busy} onClick={onPlay}
                                title={canPlay ? undefined : "Sign in to play"}>
                            {busy ? "Starting…" : "Play challenge"}
                        </button>
                        {definition.baselineDigest && (
                            <span className="lobby-verified" title={definition.baselineDigest}>
                                <span className="lobby-verified-tick">✓</span>
                                verified run #{definition.baselineDigest.slice(0, 8)}
                            </span>
                        )}
                    </div>
                </div>
                <LeaderboardBoard board={board} variant="featured"
                                  fallbackCash={definition.startingCash}/>
            </div>
        </section>
    );
}

// --- One card in the grid ---------------------------------------------------

function GameCard({definition, board, canPlay, busy, onPlay}: {
    definition: SessionDefinition;
    board: BoardState | undefined;
    canPlay: boolean;
    busy: boolean;
    onPlay: () => void;
}) {
    const artStyle = definition.backplateImageRef
        ? {backgroundImage: `url(${BackplateUrl(definition.backplateImageRef)})`}
        : undefined;
    const ranked = definition.baselineDigest !== null;

    return (
        <article className="lobby-card">
            <div className={`lobby-card-art${definition.backplateImageRef ? "" : " no-art"}`} style={artStyle}>
                <span className={`lobby-card-status ${ranked ? "ranked" : "open"}`}>
                    {ranked ? "Ranked" : "Open"}
                </span>
            </div>
            <div className="lobby-card-body">
                <span className="lobby-card-name">{definition.name}</span>
                <p className="lobby-card-desc">{definition.description}</p>
                <div className="lobby-tags">
                    {tagsFor(definition).map((tag) => (
                        <span key={tag.text} className={`lobby-tag ${tag.tone}`}>{tag.text}</span>
                    ))}
                </div>
                {ranked && (
                    <LeaderboardBoard board={board} variant="compact" fallbackCash={definition.startingCash}/>
                )}
                <div className="lobby-card-cta">
                    <button className="ml-btn-cta" disabled={!canPlay || busy} onClick={onPlay}
                            title={canPlay ? undefined : "Sign in to play"}>
                        {busy ? "Starting…" : "Play"}
                    </button>
                </div>
            </div>
        </article>
    );
}

function FreePlayCard({busy, anyBusy, onPlay}: { busy: boolean; anyBusy: boolean; onPlay: () => void }) {
    return (
        <article className="lobby-card sandbox">
            <div className="lobby-card-art no-art">
                <span className="lobby-card-status open">Sandbox</span>
            </div>
            <div className="lobby-card-body">
                <span className="lobby-card-name">Free Play</span>
                <p className="lobby-card-desc">An open sandbox — fresh random market, play at your own pace, no time limit.</p>
                <div className="lobby-tags">
                    <span className="lobby-tag">Randomised</span>
                    <span className="lobby-tag">Your pace</span>
                    <span className="lobby-tag">Unranked</span>
                </div>
                <div className="lobby-card-cta">
                    <button className="ml-btn-cta" disabled={anyBusy} onClick={onPlay}>
                        {busy ? "Starting…" : "Play"}
                    </button>
                </div>
            </div>
        </article>
    );
}

// --- The always-on leaderboard ----------------------------------------------

function LeaderboardBoard({board, variant, fallbackCash}: {
    board: BoardState | undefined;
    variant: "featured" | "compact";
    fallbackCash: number;
}) {
    const limit = variant === "featured" ? 5 : 3;

    let inner;
    if (board === undefined) {
        inner = <div className="lobby-board-empty">Reading the board…</div>;
    } else if (board === "empty") {
        inner = <div className="lobby-board-empty">Unclaimed — post the first score.</div>;
    } else {
        const rows = board.entries.slice(0, limit);
        const best = Math.max(...board.entries.map((entry) => returnPct(entry, fallbackCash)));
        inner = (
            <>
                {rows.map((entry, index) => {
                    const pct = returnPct(entry, fallbackCash);
                    return (
                        <div className="lobby-board-row" key={entry.userId}>
                            <span className={`lobby-rank${index < 3 ? ` medal-${index + 1}` : ""}`}>{index + 1}</span>
                            <span className="lobby-board-trader">
                                <span className="name">{entry.userName}</span>
                            </span>
                            <span className="lobby-board-figures">
                                <span className="lobby-board-equity">{money(entry.finalEquity)}</span>
                                <span className={`lobby-return ${pct >= 0 ? "up" : "down"}`}>{pct2(pct)}</span>
                            </span>
                        </div>
                    );
                })}
                {variant === "featured" && (
                    <div className="lobby-board-footer">
                        <span>{board.totalParticipants} trader{board.totalParticipants === 1 ? "" : "s"} ranked</span>
                        <span>best <span className="best">{pct2(best)}</span></span>
                    </div>
                )}
            </>
        );
    }

    return (
        <div className={`lobby-board ${variant}`}>
            <div className="lobby-board-title">
                <span>Leaderboard</span>
                {typeof board === "object" && (
                    <span className="lobby-board-count">{board.totalParticipants} in</span>
                )}
            </div>
            {inner}
        </div>
    );
}

// --- Derived display helpers ------------------------------------------------

// The featured spec panel: player-facing readouts drawn from the DTO. Everything is in real terms
// (minutes, dollars, headlines) — never engine internals like ticks, tempo or the sim clock.
function ReadoutGrid({definition}: { definition: SessionDefinition }) {
    const cells: {label: string; value: string; accent?: boolean}[] = [
        {label: "Length", value: durationLabel(definition)},
        {label: "News", value: newsLabel(definition), accent: definition.newsMode !== "None"},
        {label: "Market", value: definition.seedPolicy === "Fixed" ? "Same for all" : "Randomised"},
        {label: "Stocks", value: definition.universeSymbols.length > 0
            ? `${definition.universeSymbols.length} stocks` : "All stocks"},
        {label: "Starting cash", value: definition.startingCash > 0 ? money(definition.startingCash) : "—"},
        {label: "Trades", value: tradesLabel(definition)},
    ];
    return (
        <div className="lobby-readout">
            {cells.map((cell) => (
                <div className="lobby-readout-cell" key={cell.label}>
                    <div className="lobby-readout-label">{cell.label}</div>
                    <div className={`lobby-readout-value${cell.accent ? " accent" : ""}`}>{cell.value}</div>
                </div>
            ))}
        </div>
    );
}

// The short, glanceable chips on a grid card.
function tagsFor(definition: SessionDefinition): {text: string; tone: string}[] {
    const tags: {text: string; tone: string}[] = [];
    // Lead with news — it's the point of the game.
    if (definition.newsMode === "TurnBased") tags.push({text: "News waves", tone: "accent"});
    else if (definition.newsMode === "None") tags.push({text: "No news", tone: ""});
    else tags.push({text: "Live news", tone: "accent"});
    tags.push(definition.seedPolicy === "Fixed" ? {text: "Same for all", tone: "seed"} : {text: "Randomised", tone: ""});
    if (definition.tickBudget !== null) tags.push({text: durationLabel(definition), tone: ""});
    if (definition.universeSymbols.length > 0) tags.push({text: `${definition.universeSymbols.length} stocks`, tone: ""});
    return tags;
}

function newsLabel(definition: SessionDefinition): string {
    if (definition.newsMode === "None") return "No news";
    if (definition.newsMode === "TurnBased") {
        return definition.storiesPerWave ? `${definition.storiesPerWave}-story waves` : "News waves";
    }
    return "Live headlines";
}

// Real wall-clock length of a run: the tick budget spent at the game's tick rate. Locked games
// give an exact figure; player-controlled tempo can be sped up, so it's an upper bound (~).
function durationLabel(definition: SessionDefinition): string {
    if (definition.tickBudget === null) return "Open-ended";
    const seconds = (definition.tickBudget * definition.tickRateMs) / 1000;
    const approx = definition.tickRatePolicy === "Locked" ? "" : "~";
    if (seconds < 60) return `${approx}${Math.round(seconds)} sec`;
    const minutes = seconds / 60;
    return `${approx}${minutes < 10 ? Math.round(minutes * 10) / 10 : Math.round(minutes)} min`;
}

// Buy caps only matter to a player when they're tight; a huge default cap reads as "no limit".
function tradesLabel(definition: SessionDefinition): string {
    if (definition.maxTradesPerRun <= 0 || definition.maxTradesPerRun >= 1000) return "Unlimited";
    return `${definition.maxTradesPerRun} buys`;
}

function returnPct(entry: LeaderboardEntry, fallbackCash: number): number {
    const base = entry.startingCash > 0 ? entry.startingCash : fallbackCash;
    if (base <= 0) return 0;
    return ((entry.finalEquity - base) / base) * 100;
}

function money(value: number): string {
    return value.toLocaleString(undefined, {style: "currency", currency: "USD", maximumFractionDigits: 0});
}

function pct2(value: number): string {
    return `${value >= 0 ? "+" : ""}${value.toFixed(1)}%`;
}
