import { useEffect, useState } from "react";
import { useLocation } from "react-router-dom";
import { useSessionJoin } from "@/hooks/useSessionJoin.ts";
import { useSessionStream } from "@/hooks/useSessionStream.ts";
import { useSmearedMarketView } from "@/hooks/useSmearedMarketView.ts";
import { PillGroup } from "@/components/ui/PillGroup.tsx";
import { GameClock } from "@/components/ui/GameClock.tsx";
import { CHART_MODE_OPTIONS, type ChartMode } from "@/components/charts/ChartMode.ts";
import { TradingChartModal } from "@/components/trading/TradingChartModal.tsx";
import { PortfolioSidebar } from "@/components/trading/PortfolioSidebar.tsx";
import { NewsFeedPanel } from "@/components/trading/NewsFeedPanel.tsx";
import { SectorGrid } from "@/components/trading/SectorGrid.tsx";
import { TickRateControl } from "@/components/trading/TickRateControl.tsx";
import { SessionJoinBar } from "@/components/trading/SessionJoinBar.tsx";
import { RunResultsOverlay } from "@/components/trading/RunResultsOverlay.tsx";
import { NewsWaveOverlay } from "@/components/trading/NewsWaveOverlay.tsx";
import { deriveSessionStreamPhase, SessionStreamGate } from "@/components/trading/SessionStreamGate.tsx";
import { ErrorList } from "@/components/layout/Form/ErrorList.tsx";
import { availableCash as computeAvailableCash } from "@/lib/market/TicketSizing.ts";

// The MarketLab dashboard (route: "/main"). Start or join a session, then watch all 12
// instruments trade live on a shared clock. Clicking any card opens the full trading view
// (chart + book + ticket). Styled per Documentation/MarketSim/Mockups.canvas.
export function Experimental() {
    // The lobby hands a session over via router state (fresh run, or a resumed one).
    const handoff = (useLocation().state ?? {}) as {
        sessionId?: string;
        resumed?: boolean;
        definitionId?: string | null;
    };
    const {
        activeSessionId, joinInput, setJoinInput, errors, sessionBusy, startSession, joinSession,
    } = useSessionJoin(handoff.sessionId ?? null);
    const [chartMode, setChartMode] = useState<ChartMode>("line");
    const [selectedSymbol, setSelectedSymbol] = useState<string | null>(null);
    const {
        tick, history, loadProgress, warmup, portfolio, equitySeries, orders, news, sessionEnded,
        newsWave, connectionError, isReconnecting, setTickRate, placeOrder, cancelOrder,
        acknowledgeWave, dismissNewsWave,
    } = useSessionStream(activeSessionId);
    // Presentation read model: history + smear overlays for charts, tape, and prices.
    const marketView = useSmearedMarketView(tick, history);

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
    const selectedPosition = portfolio?.positions.find(p => p.symbol === selectedInstrument?.symbol);
    const ticketAvailableCash = portfolio && tick
        ? computeAvailableCash(portfolio.cash, orders, symbol => {
            const instrument = tick.instruments.find(item => item.symbol === symbol);
            return instrument?.asks[0]?.price
                ?? marketView.lastPrice(symbol, instrument?.lastPrice ?? 0);
        })
        : 0;

    return (
        <main className="experimental-page p-3">
            <SessionJoinBar joinInput={joinInput} sessionBusy={sessionBusy} activeSessionId={activeSessionId}
                onJoinInputChange={setJoinInput} onStart={startSession} onJoin={joinSession} />

            {handoff.resumed && <p className="ml-hint mt-2 mb-0">Resumed your run in progress.</p>}
            <ErrorList errors={allErrors} />

            {streamPhase === "live" && tick && (
                <>
                    <div className="d-flex align-items-center gap-3 flex-wrap my-3">
                        <TickRateControl tickRateMs={tick.tickRateMs} onChange={setTickRate} />
                        <PillGroup options={CHART_MODE_OPTIONS} value={chartMode}
                            onChange={setChartMode} ariaLabel="Chart style" />
                        {warmup && (
                            <GameClock
                                simOpenTime={warmup.simOpenTime}
                                simTime={tick.simTime}
                                eased={newsWave !== null}
                            />
                        )}
                        {newsWave && (
                            <span className="ml-hint">
                                {newsWave.totalTurns != null
                                    ? `Turn ${newsWave.turnIndex} / ${newsWave.totalTurns}`
                                    : `Turn ${newsWave.turnIndex}`}
                            </span>
                        )}
                    </div>
                    <div className="d-flex gap-3 align-items-start">
                        <div className="flex-grow-1" style={{ minWidth: 0 }}>
                            <SectorGrid instruments={tick.instruments} marketView={marketView}
                                chartMode={chartMode} onSelect={setSelectedSymbol}
                                orders={portfolio ? orders : []} />
                        </div>
                        {portfolio && <PortfolioSidebar portfolio={portfolio} equitySeries={equitySeries}
                            orders={orders} cancelOrder={cancelOrder} />}
                    </div>
                    {warmup && <NewsFeedPanel news={news} simOpenTime={warmup.simOpenTime} />}
                </>
            )}

            {activeSessionId && streamPhase !== "live" && (
                <SessionStreamGate phase={streamPhase} loadProgress={loadProgress} />
            )}

            {newsWave && !sessionEnded && (
                <NewsWaveOverlay wave={newsWave}
                    onAcknowledge={acknowledgeWave} onDismiss={dismissNewsWave} />
            )}

            {sessionEnded && (
                <RunResultsOverlay portfolio={portfolio} definitionId={handoff.definitionId ?? null} />
            )}

            {selectedInstrument && warmup && tick && (
                <TradingChartModal instrument={selectedInstrument} marketView={marketView}
                    news={news} simOpenTime={warmup.simOpenTime}
                    canTrade={portfolio !== null}
                    tradesUsed={portfolio?.tradesUsed ?? null}
                    maxTradesPerRun={portfolio?.maxTradesPerRun ?? null}
                    positionQuantity={selectedPosition?.quantity ?? 0}
                    positionAverageCost={selectedPosition?.averageCost}
                    availableCash={ticketAvailableCash}
                    markPrice={selectedPosition?.markPrice
                        ?? marketView.lastPrice(selectedInstrument.symbol, selectedInstrument.lastPrice)}
                    orders={orders}
                    placeOrder={placeOrder} cancelOrder={cancelOrder}
                    onClose={() => setSelectedSymbol(null)} />
            )}
        </main>
    );
}
