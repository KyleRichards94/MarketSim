import {useEffect, useMemo, useRef, useState} from "react";
import type {MarketTick} from "@/types/Sessions/MarketTick.ts";
import type {SmearedMarketView} from "@/lib/market/SmearedMarketView.ts";
import type {PlaceOrderRequest, PlayerOrderView} from "@/types/Sessions/Orders.ts";
import type {NewsFeedItem} from "@/types/Sessions/NewsFeed.ts";
import type {ChartSeries} from "@/lib/market/PriceHistoryCache.ts";
import {TIMEFRAMES, type TimeframeId} from "@/lib/market/Timeframes.ts";
import {PillGroup} from "@/components/ui/PillGroup.tsx";
import {CandlestickChart} from "@/components/charts/CandlestickChart.tsx";
import {Sparkline} from "@/components/charts/Sparkline.tsx";
import {ChartProtectionOverlay} from "@/components/charts/ChartProtectionOverlay.tsx";
import {CHART_MODE_OPTIONS, type ChartMode} from "@/components/charts/ChartMode.ts";
import {PriceChangeBadge, priceChangePct} from "@/components/trading/PriceChangeBadge.tsx";
import {OrderBookPanel} from "@/components/trading/OrderBookPanel.tsx";
import {NewsFeedPanel} from "@/components/trading/NewsFeedPanel.tsx";
import {TradeTicketPanel} from "@/components/trading/TradeTicketPanel.tsx";
import {
    defaultStopPrice, defaultTakePrice, deriveMark, protectionReference, stopBounds, takeBounds,
} from "@/lib/market/ProtectionPricing.ts";
// The full trading view a grid card opens into: a large historic chart with sim-time timeframe
// pills (served by the session's price history cache), the live order book + trade feed, and
// the LIVE trade ticket — orders placed here enter this instrument's shared book on the next
// engine tick. Stays live because the parent re-renders it on every frame with the
// instrument's newest snapshot.
const MODAL_CHART_HEIGHT = 320;

const TIMEFRAME_OPTIONS = TIMEFRAMES.map(timeframe => ({value: timeframe.id, label: timeframe.label}));

interface TradingChartModalProps {
    instrument: MarketTick;
    marketView: SmearedMarketView;
    news: NewsFeedItem[];
    simOpenTime: string;
    canTrade: boolean;
    tradesUsed: number | null;
    maxTradesPerRun: number | null;
    positionQuantity?: number;
    positionAverageCost?: number;
    availableCash?: number;
    markPrice?: number;
    orders: PlayerOrderView[];
    placeOrder: (request: PlaceOrderRequest) => Promise<string>;
    cancelOrder: (orderId: string) => Promise<void>;
    onClose: () => void;
}

export function TradingChartModal({instrument, marketView, news, simOpenTime, canTrade, tradesUsed, maxTradesPerRun, positionQuantity, positionAverageCost, availableCash, markPrice, orders, placeOrder, cancelOrder, onClose}: TradingChartModalProps) {
    const [timeframeId, setTimeframeId] = useState<TimeframeId>("15m");
    const [chartMode, setChartMode] = useState<ChartMode>("candles");
    const modalRef = useRef<HTMLDivElement>(null);
    const closeButtonRef = useRef<HTMLButtonElement>(null);

    const bestBid = instrument.bids[0]?.price;
    const bestAsk = instrument.asks[0]?.price;
    const mark = deriveMark(bestBid, bestAsk, markPrice);
    const reference = protectionReference(mark, positionQuantity ?? 0, positionAverageCost);
    const stops = stopBounds(mark);
    const takes = takeBounds(mark);

    const [stopPrice, setStopPrice] = useState(defaultStopPrice(mark));
    const [takePrice, setTakePrice] = useState(defaultTakePrice(mark));

    useEffect(() => {
        setStopPrice(defaultStopPrice(mark));
        setTakePrice(defaultTakePrice(mark));
    }, [instrument.symbol]);

    useEffect(() => {
        const previousOverflow = document.body.style.overflow;
        document.body.style.overflow = "hidden";
        closeButtonRef.current?.focus();

        function handleKeyDown(event: KeyboardEvent) {
            if (event.key === "Escape") {
                onClose();
                return;
            }

            if (event.key !== "Tab" || !modalRef.current) return;

            const focusables = [...modalRef.current.querySelectorAll<HTMLElement>(
                'button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])',
            )].filter((element) => !element.hasAttribute("disabled"));

            if (focusables.length === 0) return;

            const first = focusables[0];
            const last = focusables[focusables.length - 1];
            const active = document.activeElement as HTMLElement | null;

            if (event.shiftKey && active === first) {
                event.preventDefault();
                last.focus();
            } else if (!event.shiftKey && active === last) {
                event.preventDefault();
                first.focus();
            }
        }

        window.addEventListener("keydown", handleKeyDown);
        return () => {
            document.body.style.overflow = previousOverflow;
            window.removeEventListener("keydown", handleKeyDown);
        };
    }, [onClose]);

    const timeframe = TIMEFRAMES.find(option => option.id === timeframeId) ?? TIMEFRAMES[0];
    const series = marketView.chartSeries(instrument.symbol, timeframe);
    const displayPrice = marketView.lastPrice(instrument.symbol, instrument.lastPrice);
    const smearedTrades = marketView.tape(instrument.symbol);
    const symbolOrders = orders.filter(order => order.symbol === instrument.symbol);
    const workingOrders = symbolOrders.filter(order => order.status === "Working");
    const armedStopPrice = workingOrders.find(order => order.type === "StopLoss")?.triggerPrice ?? null;
    const armedTakePrice = workingOrders.find(order => order.type === "TakeProfit")?.triggerPrice ?? null;

    const chartScalePrices = useMemo(() => chartMode === "candles"
        ? series.buckets.flatMap(bucket => [bucket.high, bucket.low])
        : series.buckets.map(bucket => bucket.close), [chartMode, series.buckets]);

    return (
        <div className="ml-modal-backdrop" onClick={onClose}>
            <div ref={modalRef} className="ml-modal" role="dialog" aria-modal="true"
                 aria-labelledby="trading-modal-title"
                 onClick={(event) => event.stopPropagation()}>
                <ModalHeader instrument={instrument} displayPrice={displayPrice} series={series}
                             onClose={onClose} closeButtonRef={closeButtonRef}/>

                <div className="row g-3 mt-1 ml-modal-body">
                    <div className="col-lg-8 ml-modal-main">
                        <div className="ml-modal-chart-block">
                            <div className="d-flex align-items-center gap-2 flex-wrap mb-2">
                                <PillGroup options={TIMEFRAME_OPTIONS} value={timeframeId}
                                           onChange={setTimeframeId} ariaLabel="Timeframe"/>
                                <PillGroup options={CHART_MODE_OPTIONS} value={chartMode}
                                           onChange={setChartMode} ariaLabel="Chart style"/>
                                <span className="ml-hint ms-auto">{series.ticksPerBucket} tick/candle</span>
                            </div>
                            {chartMode === "candles"
                                ? (
                                    <ChartProtectionOverlay
                                        height={MODAL_CHART_HEIGHT}
                                        scalePrices={chartScalePrices}
                                        referencePrice={reference}
                                        stopPrice={stopPrice}
                                        takePrice={takePrice}
                                        stopMin={stops.min}
                                        stopMax={stops.max}
                                        takeMin={takes.min}
                                        takeMax={takes.max}
                                        onStopChange={setStopPrice}
                                        onTakeChange={setTakePrice}
                                        armedStopPrice={armedStopPrice}
                                        armedTakePrice={armedTakePrice}>
                                        <CandlestickChart candles={series.buckets} height={MODAL_CHART_HEIGHT}/>
                                    </ChartProtectionOverlay>
                                )
                                : (
                                    <ChartProtectionOverlay
                                        height={MODAL_CHART_HEIGHT}
                                        scalePrices={chartScalePrices}
                                        referencePrice={reference}
                                        stopPrice={stopPrice}
                                        takePrice={takePrice}
                                        stopMin={stops.min}
                                        stopMax={stops.max}
                                        takeMin={takes.min}
                                        takeMax={takes.max}
                                        onStopChange={setStopPrice}
                                        onTakeChange={setTakePrice}
                                        armedStopPrice={armedStopPrice}
                                        armedTakePrice={armedTakePrice}>
                                        <Sparkline values={series.buckets.map(bucket => bucket.close)}
                                                   height={MODAL_CHART_HEIGHT}/>
                                    </ChartProtectionOverlay>
                                )}
                            <WindowStats series={series}/>
                        </div>
                        <NewsFeedPanel
                            news={news}
                            simOpenTime={simOpenTime}
                            symbol={instrument.symbol}
                            title={`${instrument.symbol} — Company Wire`}
                            variant="modal"
                            emptyMessage={`No ${instrument.symbol} coverage yet — company stories appear here when news breaks.`}
                        />
                    </div>
                    <div className="col-lg-4 ml-modal-sidebar-col">
                        <OrderBookPanel instrument={instrument} trades={smearedTrades}/>
                        <TradeTicketPanel symbol={instrument.symbol} bestBid={bestBid} bestAsk={bestAsk}
                                          markPrice={markPrice} positionQuantity={positionQuantity}
                                          positionAverageCost={positionAverageCost}
                                          availableCash={availableCash}
                                          stopPrice={stopPrice} takePrice={takePrice}
                                          onStopChange={setStopPrice} onTakeChange={setTakePrice}
                                          canTrade={canTrade} tradesUsed={tradesUsed} maxTradesPerRun={maxTradesPerRun}
                                          orders={symbolOrders}
                                          placeOrder={placeOrder} cancelOrder={cancelOrder}/>
                    </div>
                </div>
            </div>
        </div>
    );
}

// Symbol, sector, live price and the move over the visible window — the same story the chart
// below tells — plus the shock badge when news is in force.
function ModalHeader({instrument, displayPrice, series, onClose, closeButtonRef}: {
    instrument: MarketTick;
    displayPrice: number;
    series: ChartSeries;
    onClose: () => void;
    closeButtonRef: React.RefObject<HTMLButtonElement | null>;
}) {
    const changePct = priceChangePct(displayPrice, series.buckets[0]?.open);

    return (
        <div className="d-flex align-items-start gap-3 flex-wrap">
            <div>
                <span id="trading-modal-title" className="ml-symbol fs-4">{instrument.symbol}</span>
                <span className="ml-hint ms-2">{instrument.sector}</span>
            </div>
            <div className="ml-price fs-4">
                {displayPrice.toLocaleString(undefined, {minimumFractionDigits: 2, maximumFractionDigits: 2})}
            </div>
            <PriceChangeBadge changePct={changePct} decimals={2} className="fs-6"/>
            <button ref={closeButtonRef} type="button" className="ml-modal-close ms-auto" aria-label="Close" onClick={onClose}>×</button>
        </div>
    );
}

// Open / high / low / volume across the buckets on screen.
function WindowStats({series}: { series: ChartSeries }) {
    if (series.buckets.length === 0)
        return <div className="ml-hint mt-2">gathering history…</div>;

    const windowHigh = Math.max(...series.buckets.map(bucket => bucket.high));
    const windowLow = Math.min(...series.buckets.map(bucket => bucket.low));
    const windowVolume = series.buckets.reduce((sum, bucket) => sum + bucket.volume, 0);

    return (
        <div className="ml-stat-row mt-2">
            <Stat label="open" value={series.buckets[0].open.toFixed(2)}/>
            <Stat label="high" value={windowHigh.toFixed(2)}/>
            <Stat label="low" value={windowLow.toFixed(2)}/>
            <Stat label="volume" value={windowVolume.toLocaleString()}/>
        </div>
    );
}

function Stat({label, value}: { label: string; value: string }) {
    return (
        <span className="ml-stat">
            <span className="label">{label}</span>
            <span className="value">{value}</span>
        </span>
    );
}
