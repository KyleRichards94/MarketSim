import {useEffect, useState} from "react";
import {useSessionJoin} from "@/hooks/useSessionJoin.ts";
import {useSessionStream} from "@/hooks/useSessionStream.ts";
import {PillGroup} from "@/components/ui/PillGroup.tsx";
import {GameClock} from "@/components/ui/GameClock.tsx";
import {CHART_MODE_OPTIONS, type ChartMode} from "@/components/charts/ChartMode.ts";
import {TradingChartModal} from "@/components/trading/TradingChartModal.tsx";
import {PortfolioSidebar} from "@/components/trading/PortfolioSidebar.tsx";
import {NewsFeedPanel} from "@/components/trading/NewsFeedPanel.tsx";
import {SectorGrid} from "@/components/trading/SectorGrid.tsx";
import {TickRateControl} from "@/components/trading/TickRateControl.tsx";
import {SessionJoinBar} from "@/components/trading/SessionJoinBar.tsx";
import {deriveSessionStreamPhase, SessionStreamGate} from "@/components/trading/SessionStreamGate.tsx";
import {ErrorList} from "@/components/layout/Form/ErrorList.tsx";

// The MarketLab dashboard (route: "/main"). Start or join a session, then watch all 12
// instruments trade live on a shared clock. Clicking any card opens the full trading view
// (chart + book + ticket). Styled per Documentation/MarketSim/Mockups.canvas.
export function Experimental() {
    const {
        activeSessionId, joinInput, setJoinInput, errors, sessionBusy, startSession, joinSession,
    } = useSessionJoin();
    const [chartMode, setChartMode] = useState<ChartMode>("line");
    const [selectedSymbol, setSelectedSymbol] = useState<string | null>(null);
    const {
        tick, history, loadProgress, warmup, portfolio, equitySeries, orders, news,
        connectionError, isReconnecting, setTickRate, placeOrder, cancelOrder,
    } = useSessionStream(activeSessionId);

    useEffect(() => {
        setSelectedSymbol(null);
    }, [activeSessionId]);

    const selectedInstrument = selectedSymbol
        ? tick?.instruments.find(instrument => instrument.symbol === selectedSymbol) ?? null
        : null;

    const streamPhase = deriveSessionStreamPhase({
        sessionId: activeSessionId,
        tick,
        loadProgress,
        connectionError,
        isReconnecting,
    });

    const allErrors = connectionError ? [...errors, connectionError] : errors;

    return (
        <main className="experimental-page p-3">
            <SessionJoinBar joinInput={joinInput} sessionBusy={sessionBusy} activeSessionId={activeSessionId}
                            onJoinInputChange={setJoinInput} onStart={startSession} onJoin={joinSession}/>

            <ErrorList errors={allErrors}/>

            {streamPhase === "live" && tick && (
                <>
                    <div className="d-flex align-items-center gap-3 flex-wrap my-3">
                        <TickRateControl tickRateMs={tick.tickRateMs} onChange={setTickRate}/>
                        <PillGroup options={CHART_MODE_OPTIONS} value={chartMode}
                                   onChange={setChartMode} ariaLabel="Chart style"/>
                        {warmup && <GameClock simOpenTime={warmup.simOpenTime} simTime={tick.simTime}/>}
                    </div>
                    <div className="d-flex gap-3 align-items-start">
                        <div className="flex-grow-1" style={{minWidth: 0}}>
                            <SectorGrid instruments={tick.instruments} history={history}
                                        chartMode={chartMode} onSelect={setSelectedSymbol}/>
                            <div className="ml-footer-note">
                                {tick.instruments.map(instrument => instrument.symbol).join(" · ")} — {tick.instruments.length} total
                                {warmup && (
                                    <span className="ms-2" title={`Warm-up digest ${warmup.digest} — identical for every run of this seed`}>
                                        · scenario <span className="font-monospace">{warmup.digest.slice(0, 8).toLowerCase()}</span>
                                    </span>
                                )}
                            </div>
                        </div>
                        {portfolio && <PortfolioSidebar portfolio={portfolio} equitySeries={equitySeries}
                                                        orders={orders} cancelOrder={cancelOrder}/>}
                    </div>
                    {warmup && <NewsFeedPanel news={news} simOpenTime={warmup.simOpenTime}/>}
                </>
            )}

            {activeSessionId && streamPhase !== "live" && (
                <SessionStreamGate phase={streamPhase} loadProgress={loadProgress}/>
            )}

            {selectedInstrument && (
                <TradingChartModal instrument={selectedInstrument} history={history}
                                   canTrade={portfolio !== null} orders={orders}
                                   placeOrder={placeOrder} cancelOrder={cancelOrder}
                                   onClose={() => setSelectedSymbol(null)}/>
            )}
        </main>
    );
}
