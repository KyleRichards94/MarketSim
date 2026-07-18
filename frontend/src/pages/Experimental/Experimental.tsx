import {useState} from "react";
import {StartSession} from "@/lib/api/Sessions/StartSession.ts";
import {useSessionStream} from "@/hooks/useSessionStream.ts";
import {JoinSession} from "@/lib/api/Sessions/JoinSession.ts";
import {Sparkline} from "@/components/charts/Sparkline.tsx";
import {CandlestickChart} from "@/components/charts/CandlestickChart.tsx";
import {PillGroup} from "@/components/ui/PillGroup.tsx";
import {GameClock} from "@/components/ui/GameClock.tsx";
import {SessionLoadingPanel} from "@/components/ui/SessionLoadingPanel.tsx";
import {CHART_MODE_OPTIONS, type ChartMode} from "@/components/charts/ChartMode.ts";
import {TradingChartModal} from "@/components/trading/TradingChartModal.tsx";
import {PortfolioSidebar} from "@/components/trading/PortfolioSidebar.tsx";
import {NewsFeedPanel} from "@/components/trading/NewsFeedPanel.tsx";
import type {SessionHistoryCache} from "@/lib/market/PriceHistoryCache.ts";
import type {MarketTick, SessionTick} from "@/types/Sessions/MarketTick.ts";

// The pacing bounds the user may play with, mirrored from the hub's server-side clamps.
const MIN_TICK_RATE_MS = 25;
const MAX_TICK_RATE_MS = 2000;

// How many recent frames the card sparkline shows, and how the card candle view is served
// from the history cache's 10-tick consolidation level.
const CARD_SPARKLINE_FRAMES = 120;
const CARD_CANDLE_TICKS_PER_BUCKET = 10;
const CARD_CANDLE_COUNT = 30;

// The MarketLab dashboard (route: "/main"). Start or join a session, then watch all 12
// instruments trade live on a shared clock. Clicking any card opens the full trading view
// (chart + book + ticket). Styled per Documentation/MarketSim/Mockups.canvas.
export function Experimental() {
    const [activeSessionId, setActiveSessionId] = useState<string | null>(null);
    const [joinInput, setJoinInput] = useState<string>("");
    const [, setErrors] = useState<string[]>([]);
    const [sessionBusy, setSessionBusy] = useState<"start" | "join" | null>(null);
    const [chartMode, setChartMode] = useState<ChartMode>("line");
    const [selectedSymbol, setSelectedSymbol] = useState<string | null>(null);
    const {tick, history, loadProgress, warmup, portfolio, equitySeries, orders, news, setTickRate, placeOrder, cancelOrder} = useSessionStream(activeSessionId);

    async function HandleStartSession() {
        if (sessionBusy !== null) return;
        setSessionBusy("start");
        const result = await StartSession();

        if (result.ok) {
            setErrors([]);
            setActiveSessionId(result.data.sessionID);
        } else {
            console.error(result.error);
            setErrors(result.error.errors);
        }
        setSessionBusy(null);
    }

    async function HandleJoinSession() {
        if (sessionBusy !== null || joinInput.trim() === "") return;
        setSessionBusy("join");
        const result = await JoinSession(joinInput);

        if (result.ok) {
            setErrors([]);
            setActiveSessionId(result.data.sessionID);
        } else {
            console.error(result.error);
            setErrors(result.error.errors);
        }
        setSessionBusy(null);
    }

    // The modal reads the selected instrument off the live frame so it updates every tick.
    const selectedInstrument = selectedSymbol
        ? tick?.instruments.find(instrument => instrument.symbol === selectedSymbol) ?? null
        : null;

    return (
        <main className="experimental-page p-3">
            <div className="d-flex gap-2 align-items-center flex-wrap">
                <button className="ml-btn-cta" onClick={HandleStartSession} disabled={sessionBusy !== null}>
                    {sessionBusy === "start" ? "Starting…" : "+ Start Session"}
                </button>
                <input className="ml-input-dashed" type="text" placeholder="Session id..."
                       value={joinInput} disabled={sessionBusy !== null}
                       onChange={(e) => setJoinInput(e.currentTarget.value)}/>
                <button className="ml-btn-outline" onClick={HandleJoinSession}
                        disabled={sessionBusy !== null || joinInput.trim() === ""}>
                    {sessionBusy === "join" ? "Joining…" : "Join"}
                </button>
                {activeSessionId
                    ? <span className="ml-hint">Session: {activeSessionId}</span>
                    : <span className="ml-hint">click any card → trading view</span>}
            </div>

            {/*<ListErrors errors={errors} filter={() => true}/>*/}

            {tick
                ? (<>
                    <div className="d-flex align-items-center gap-3 flex-wrap my-3">
                        <TickRateControl tick={tick} setTickRate={setTickRate}/>
                        <PillGroup options={CHART_MODE_OPTIONS} value={chartMode}
                                   onChange={setChartMode} ariaLabel="Chart style"/>
                        {/* The game clock: years and seasons wheeling past, not a timestamp. */}
                        {warmup && <GameClock simOpenTime={warmup.simOpenTime} simTime={tick.simTime}/>}
                    </div>
                    <div className="d-flex gap-3 align-items-start">
                        <div className="flex-grow-1" style={{minWidth: 0}}>
                            <SectorGrid instruments={tick.instruments} history={history}
                                        chartMode={chartMode} onSelect={setSelectedSymbol}/>
                            <div className="ml-footer-note">
                                {tick.instruments.map(i => i.symbol).join(" · ")} — {tick.instruments.length} total
                                {warmup && (
                                    <span className="ms-2" title={`Warm-up digest ${warmup.digest} — identical for every run of this seed`}>
                                        · scenario <span className="font-monospace">{warmup.digest.slice(0, 8).toLowerCase()}</span>
                                    </span>
                                )}
                            </div>
                        </div>
                        {/* Anonymous connections spectate — no account, no sidebar. */}
                        {portfolio && <PortfolioSidebar portfolio={portfolio} equitySeries={equitySeries}
                                                        orders={orders} cancelOrder={cancelOrder}/>}
                    </div>
                    {/* All news lives on the wire below the grid — the cards stay indicator-free. */}
                    {warmup && <NewsFeedPanel news={news} simOpenTime={warmup.simOpenTime}/>}
                </>)
                : activeSessionId && (loadProgress
                    ? <SessionLoadingPanel progress={loadProgress}/>
                    : <p className="ml-hint mt-3">Connecting…</p>)}

            {selectedInstrument && (
                <TradingChartModal instrument={selectedInstrument} history={history}
                                   canTrade={portfolio !== null} orders={orders}
                                   placeOrder={placeOrder} cancelOrder={cancelOrder}
                                   onClose={() => setSelectedSymbol(null)}/>
            )}
        </main>
    );
}

// The pacing knob: drag to set the wall-clock milliseconds between market ticks. The slider is
// the user's direct hand on the tick rate; the server clamps it and locked game-types reject it.
// Slider is inverted (right = faster) so it reads like a throttle.
function TickRateControl({tick: sessionStream, setTickRate}: { tick: SessionTick; setTickRate: (ms: number) => void }) {
    const [pendingRate, setPendingRate] = useState<number | null>(null);
    const displayedRate = pendingRate ?? sessionStream.tickRateMs;

    function HandleSlide(rawValue: number) {
        const _Rate = MAX_TICK_RATE_MS + MIN_TICK_RATE_MS - rawValue; // invert: right = faster
        setPendingRate(_Rate);
        setTickRate(_Rate);
    }

    return (
        <span className="ml-chip" title="Wall-clock time between market ticks">
            tick rate
            <input type="range" style={{accentColor: "var(--ml-tropical-teal)"}}
                   min={MIN_TICK_RATE_MS} max={MAX_TICK_RATE_MS} step={25}
                   value={MAX_TICK_RATE_MS + MIN_TICK_RATE_MS - displayedRate}
                   onChange={(e) => HandleSlide(Number(e.currentTarget.value))}/>
            <span className="font-monospace">{displayedRate}ms</span>
        </span>
    );
}

// The 4x3 grid: one column per sector, three instruments each.
function SectorGrid({instruments, history, chartMode, onSelect}: {
    instruments: MarketTick[];
    history: SessionHistoryCache;
    chartMode: ChartMode;
    onSelect: (symbol: string) => void;
}) {
    const sectors = [...new Set(instruments.map(i => i.sector))];

    return (
        <div className="row g-3">
            {sectors.map(sector => (
                <div className="col-md-3" key={sector}>
                    <h6 className="ml-section-title">{sector}</h6>
                    {instruments.filter(i => i.sector === sector).map(inst => (
                        <InstrumentCard key={inst.symbol} inst={inst} history={history}
                                        chartMode={chartMode} onSelect={onSelect}/>
                    ))}
                </div>
            ))}
        </div>
    );
}

// One instrument, per the mockup card: symbol + % change up top, the movement chart, the big
// price, and a muted quote/volume row. News never appears here — it breaks on the Market Wire
// below the grid, unattributed to price direction. Clicking opens the full trading view.
function InstrumentCard({inst, history, chartMode, onSelect}: {
    inst: MarketTick;
    history: SessionHistoryCache;
    chartMode: ChartMode;
    onSelect: (symbol: string) => void;
}) {
    const bestBid = inst.bids[0]?.price;
    const bestAsk = inst.asks[0]?.price;
    const tickVolume = inst.trades.reduce((sum, t) => sum + t.quantity, 0);
    const sparklinePrices = history.recentPrices(inst.symbol, CARD_SPARKLINE_FRAMES);

    // Change over the visible chart window — the same story the sparkline tells.
    const windowStart = sparklinePrices[0];
    const changePct = windowStart ? ((inst.lastPrice - windowStart) / windowStart) * 100 : null;
    const isUp = (changePct ?? 0) >= 0;

    return (
        <div className="ml-card ml-card-clickable" role="button" tabIndex={0}
             onClick={() => onSelect(inst.symbol)}
             onKeyDown={(e) => e.key === "Enter" && onSelect(inst.symbol)}>
            <div className="d-flex justify-content-between align-items-baseline">
                <span className="ml-symbol">{inst.symbol}</span>
                {changePct !== null && (
                    <span className={`ml-change ${isUp ? "up" : "down"}`}>
                        {isUp ? "▲" : "▼"} {Math.abs(changePct).toFixed(1)}%
                    </span>
                )}
            </div>
            {chartMode === "line"
                ? <Sparkline values={sparklinePrices}/>
                : <CandlestickChart
                    candles={history.recentBuckets(inst.symbol, CARD_CANDLE_TICKS_PER_BUCKET, CARD_CANDLE_COUNT)}/>}
            <div className="ml-price mt-1">
                {inst.lastPrice.toLocaleString(undefined, {minimumFractionDigits: 2, maximumFractionDigits: 2})}
            </div>
            <div className="ml-quote-row mt-1">
                <span className="bid">{bestBid?.toFixed(2) ?? "—"}</span>
                <span>bid · ask</span>
                <span className="ask">{bestAsk?.toFixed(2) ?? "—"}</span>
            </div>
            <div className="ml-quote-row"><span>vol/tick: {tickVolume.toLocaleString()}</span></div>
        </div>
    );
}
