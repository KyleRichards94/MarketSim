import type {ChartSeries, PriceBucket, SessionHistoryCache} from "@/lib/market/PriceHistoryCache.ts";
import {overlayBuckets, overlayLastPrice, overlayPrices, overlaySeries} from "@/lib/market/SmearChartOverlay.ts";
import type {TimeframeOption} from "@/lib/market/Timeframes.ts";
import type {SessionSmear} from "@/hooks/useSessionSmear.ts";
import type {TradeView} from "@/types/Sessions/MarketTick.ts";

// The presentation-facing read model: raw session history with smear applied at query time.
// UI components consume this instead of wiring history + overlay calls themselves.
export class SmearedMarketView {
    private readonly history: SessionHistoryCache;
    private readonly smear: SessionSmear;

    constructor(history: SessionHistoryCache, smear: SessionSmear) {
        this.history = history;
        this.smear = smear;
    }

    tape(symbol: string): TradeView[] {
        return this.smear.tapeFor(symbol);
    }

    chartSeries(symbol: string, timeframe: TimeframeOption): ChartSeries {
        return overlaySeries(this.history.chartSeries(symbol, timeframe), this.smear.frameViewFor(symbol));
    }

    recentPrices(symbol: string, count: number): number[] {
        return overlayPrices(this.history.recentPrices(symbol, count), this.smear.frameViewFor(symbol));
    }

    recentBuckets(symbol: string, ticksPerBucket: number, count: number): PriceBucket[] {
        return overlayBuckets(
            this.history.recentBuckets(symbol, ticksPerBucket, count),
            this.smear.frameViewFor(symbol),
        );
    }

    lastPrice(symbol: string, rawLastPrice: number): number {
        return overlayLastPrice(rawLastPrice, this.smear.frameViewFor(symbol));
    }
}
