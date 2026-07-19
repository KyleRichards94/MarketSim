import type {KeyboardEvent} from "react";
import {Sparkline} from "@/components/charts/Sparkline.tsx";
import {CandlestickChart} from "@/components/charts/CandlestickChart.tsx";
import {PriceChangeBadge, priceChangePct} from "@/components/trading/PriceChangeBadge.tsx";
import type {ChartMode} from "@/components/charts/ChartMode.ts";
import type {SessionHistoryCache} from "@/lib/market/PriceHistoryCache.ts";
import type {SmearFrameView} from "@/lib/market/TradeSmear.ts";
import {overlayBuckets, overlayLastPrice, overlayPrices} from "@/lib/market/SmearChartOverlay.ts";
import type {MarketTick} from "@/types/Sessions/MarketTick.ts";

// How many recent frames the card sparkline shows, and how the card candle view is served
// from the history cache's finest consolidation level (20 ticks per bucket).
export const CARD_SPARKLINE_FRAMES = 120;
export const CARD_CANDLE_TICKS_PER_BUCKET = 20;
export const CARD_CANDLE_COUNT = 30;

// One instrument, per the mockup card: symbol + % change up top, the movement chart, the big
// price, and a muted quote/volume row. News never appears here — it breaks on the Market Wire
// below the grid, unattributed to price direction. Clicking opens the full trading view.
export function InstrumentCard({inst, history, smearFrameView, chartMode, onSelect}: {
    inst: MarketTick;
    history: SessionHistoryCache;
    // The smear's mid-frame view (null = no smear / spectating a symbol with no buffer yet):
    // the mini chart's newest point and the big price walk its reveals; raw when complete.
    smearFrameView: SmearFrameView | null;
    chartMode: ChartMode;
    onSelect: (symbol: string) => void;
}) {
    const bestBid = inst.bids[0]?.price;
    const bestAsk = inst.asks[0]?.price;
    const tickVolume = inst.trades.reduce((sum, trade) => sum + trade.quantity, 0);
    const sparklinePrices = overlayPrices(history.recentPrices(inst.symbol, CARD_SPARKLINE_FRAMES), smearFrameView);
    const displayPrice = overlayLastPrice(inst.lastPrice, smearFrameView);
    const changePct = priceChangePct(displayPrice, sparklinePrices[0]);

    function handleSelect() {
        onSelect(inst.symbol);
    }

    function handleKeyDown(event: KeyboardEvent) {
        if (event.key === "Enter" || event.key === " ") {
            event.preventDefault();
            handleSelect();
        }
    }

    return (
        <div className="ml-card ml-card-clickable" role="button" tabIndex={0}
             aria-label={`Open ${inst.symbol} trading view`}
             onClick={handleSelect} onKeyDown={handleKeyDown}>
            <div className="d-flex justify-content-between align-items-baseline">
                <span className="ml-symbol">{inst.symbol}</span>
                <PriceChangeBadge changePct={changePct} decimals={1}/>
            </div>
            {chartMode === "line"
                ? <Sparkline values={sparklinePrices}/>
                : <CandlestickChart
                    candles={overlayBuckets(
                        history.recentBuckets(inst.symbol, CARD_CANDLE_TICKS_PER_BUCKET, CARD_CANDLE_COUNT),
                        smearFrameView)}/>}
            <div className="ml-price mt-1">
                {displayPrice.toLocaleString(undefined, {minimumFractionDigits: 2, maximumFractionDigits: 2})}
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
