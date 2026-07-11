import {useState} from "react";
import {Button} from "react-bootstrap";
import {StartSession} from "@/lib/api/Sessions/StartSession.ts";
import {useSessionStream} from "@/hooks/useSessionStream.ts";
import {JoinSession} from "@/lib/api/Sessions/JoinSession.ts";
import {ListErrors} from "@/pages/CreateAccountPage/CreateAccountPage.tsx";
import {Sparkline} from "@/components/ui/Sparkline.tsx";
import {CandlestickChart} from "@/components/ui/CandlestickChart.tsx";
import type {ActiveShockView, MarketTick, SessionTick} from "@/types/Sessions/MarketTick.ts";

// The speed dial, mirrored from SessionMarket on the backend. Index = speed level.
const SPEED_LABELS = ["Real-time", "1 min / tick", "15 min / tick", "1 hour / tick", "1 day / tick"];

// How each ticker's price movement is drawn on the grid.
type ChartMode = "line" | "candles";

// Skeleton page for the main application (route: "/main"). Start or join a session, then watch
// all 12 instruments trade live on a shared clock you can ramp from real-time up to a day/tick.
export function Experimental() {
    const [activeSessionId, setActiveSessionId] = useState<string | null>(null);
    const [joinInput, setJoinInput] = useState<string>("");
    const [errors, setErrors] = useState<string[]>([]);
    const [chartMode, setChartMode] = useState<ChartMode>("line");
    const {tick, priceHistory, setSpeed} = useSessionStream(activeSessionId);

    async function HandleStartSession() {
        const _Result = await StartSession();

        if (_Result.ok) {
            setErrors([]);
            setActiveSessionId(_Result.data.sessionID);
        } else {
            console.error(_Result.error);
            setErrors(_Result.error.errors);
        }
    }

    async function HandleJoinSession() {
        const _Result = await JoinSession(joinInput);

        if (_Result.ok) {
            setErrors([]);
            setActiveSessionId(_Result.data.sessionID);
        } else {
            console.error(_Result.error);
            setErrors(_Result.error.errors);
        }
    }

    return (
        <main className="experimental-page text-white p-3">
            <div className="d-flex gap-2 align-items-center flex-wrap">
                <Button onClick={HandleStartSession}>Start Session</Button>
                <input className="form-control w-auto" type="text" placeholder="Session id"
                       value={joinInput} onInput={(e) => setJoinInput(e.currentTarget.value)}/>
                <Button variant="outline-light" onClick={HandleJoinSession}>Join</Button>
                {activeSessionId && <span className="small text-muted">Session: {activeSessionId}</span>}
            </div>

            <ListErrors errors={errors} filter={() => true}/>

            {tick
                ? (<>
                    <div className="d-flex align-items-center gap-3 flex-wrap">
                        <SpeedControl tick={tick} setSpeed={setSpeed}/>
                        <ChartModeToggle mode={chartMode} setMode={setChartMode}/>
                    </div>
                    <SectorGrid instruments={tick.instruments} priceHistory={priceHistory} chartMode={chartMode}/>
                </>)
                : activeSessionId && <p className="text-muted mt-3">Connecting…</p>}
        </main>
    );
}

// The shared clock read-out and the speed dial. Bumping the speed ramps simulated time and
// volume per tick for the whole session at once.
function SpeedControl({tick: sessionStream, setSpeed}: { tick: SessionTick; setSpeed: (level: number) => void }) {
    return (
        <div className="d-flex align-items-center gap-3 my-3 flex-wrap">
            <span className="badge bg-secondary font-monospace">
                Sim clock: {new Date(sessionStream.simTime).toLocaleString()}
            </span>
            <div className="btn-group btn-group-sm">
                {SPEED_LABELS.map((label, level) => (
                    <button key={level} type="button"
                            className={`btn ${level === sessionStream.speedLevel ? "btn-primary" : "btn-outline-primary"}`}
                            onClick={() => setSpeed(level)}>
                        {label}
                    </button>
                ))}
            </div>
        </div>
    );
}

// Switches every ticker card between the sparkline and the candlestick view.
function ChartModeToggle({mode, setMode}: { mode: ChartMode; setMode: (mode: ChartMode) => void }) {
    return (
        <div className="btn-group btn-group-sm my-3" role="group" aria-label="Chart style">
            <button type="button"
                    className={`btn ${mode === "line" ? "btn-secondary" : "btn-outline-secondary"}`}
                    onClick={() => setMode("line")}>
                Line
            </button>
            <button type="button"
                    className={`btn ${mode === "candles" ? "btn-secondary" : "btn-outline-secondary"}`}
                    onClick={() => setMode("candles")}>
                Candles
            </button>
        </div>
    );
}

// The 4x3 grid: one column per sector, three instruments each.
function SectorGrid({instruments, priceHistory, chartMode}: {
    instruments: MarketTick[];
    priceHistory: Record<string, number[]>;
    chartMode: ChartMode;
}) {
    const sectors = [...new Set(instruments.map(i => i.sector))];

    return (
        <div className="row g-3">
            {sectors.map(sector => (
                <div className="col-md-3" key={sector}>
                    <h6 className="text-uppercase text-muted border-bottom pb-1">{sector}</h6>
                    {instruments.filter(i => i.sector === sector).map(inst => (
                        <InstrumentCard key={inst.symbol} inst={inst}
                                        history={priceHistory[inst.symbol] ?? []} chartMode={chartMode}/>
                    ))}
                </div>
            ))}
        </div>
    );
}

// One instrument: last price, top of book (best bid / ask), the price-movement chart (sparkline
// or candles, per the toggle), and the volume that traded this tick.
function InstrumentCard({inst, history, chartMode}: { inst: MarketTick; history: number[]; chartMode: ChartMode }) {
    const bestBid = inst.bids[0]?.price;
    const bestAsk = inst.asks[0]?.price;
    const tickVolume = inst.trades.reduce((sum, t) => sum + t.quantity, 0);

    return (
        <div className="card bg-dark border-secondary text-white mb-2">
            <div className="card-body p-2">
                <div className="d-flex justify-content-between align-items-baseline">
                    <strong>{inst.symbol}</strong>
                    <span className="font-monospace fs-6">{inst.lastPrice.toFixed(2)}</span>
                </div>
                {chartMode === "line"
                    ? <Sparkline values={history}/>
                    : <CandlestickChart values={history} ticksPerCandle={10}/>}
                <div className="d-flex justify-content-between font-monospace small mt-1">
                    <span className="text-success">{bestBid?.toFixed(2) ?? "—"}</span>
                    <span className="text-muted">bid · ask</span>
                    <span className="text-danger">{bestAsk?.toFixed(2) ?? "—"}</span>
                </div>
                <div className="small text-muted mt-1">vol/tick: {tickVolume.toLocaleString()}</div>
                {inst.activeShock && <ShockBadge shock={inst.activeShock}/>}
            </div>
        </div>
    );
}

// Compact indicator that a news shock is in force on this ticker. Phase 3 expands this into the
// full article (details, forecasts, expert opinions, flow-on vectors).
function ShockBadge({shock}: { shock: ActiveShockView }) {
    const bullish = shock.direction === "Bullish";
    const remainingMinutes = Math.round(shock.remainingSeconds / 60);

    return (
        <div className={`mt-2 p-1 rounded small border ${bullish ? "border-success" : "border-danger"}`}>
            <div className={bullish ? "text-success" : "text-danger"}>
                {bullish ? "▲" : "▼"} {shock.headline}
            </div>
            <div className="text-muted" style={{fontSize: "0.7rem"}}>
                {(shock.magnitude * 100).toFixed(0)}% · {remainingMinutes}m left
            </div>
        </div>
    );
}
