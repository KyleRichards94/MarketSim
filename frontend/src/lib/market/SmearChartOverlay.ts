import type {ChartSeries, PriceBucket} from "@/lib/market/PriceHistoryCache.ts";
import type {SmearFrameView} from "@/lib/market/TradeSmear.ts";

// SMEAR CHART OVERLAY — pure display-time functions that re-shape the LAST bucket of a raw
// chart series so the forming candle walks the smeared prints instead of jumping once per
// frame. The history cache already folded the frame's FINAL state into that bucket, so the
// overlay subtracts the frame's contribution and re-adds only what the smear has revealed:
// close follows the revealed prints (holding the previous frame's price until the first one
// lands), volume grows print by print.
//
// ISOLATION: these functions copy — the cache's arrays and the chart components are never
// touched, and once the frame is fully revealed (`complete`) they return the raw input
// unchanged, so a finished tick is byte-identical to the unsmeared chart. High/low stay raw
// (a max can't be un-merged from a bucket without re-walking every sample); the wick may
// therefore appear a beat before the close walks out to meet it — an accepted, minor tell.

export function overlayBuckets(buckets: PriceBucket[], view: SmearFrameView | null): PriceBucket[] {
    if (!view || view.complete || buckets.length === 0)
        return buckets;

    const rawLast = buckets[buckets.length - 1];
    const formingClose = view.revealedClose ?? rawLast.close;
    const formingBucket: PriceBucket = {
        ...rawLast,
        close: formingClose,
        high: Math.max(rawLast.high, formingClose),
        low: Math.min(rawLast.low, formingClose),
        volume: Math.max(0, rawLast.volume - view.frameVolume + view.revealedVolume),
    };

    return [...buckets.slice(0, -1), formingBucket];
}

export function overlaySeries(series: ChartSeries, view: SmearFrameView | null): ChartSeries {
    const buckets = overlayBuckets(series.buckets, view);
    return buckets === series.buckets ? series : {...series, buckets};
}

// The sparkline variant: the last close walks the revealed prints.
export function overlayPrices(prices: number[], view: SmearFrameView | null): number[] {
    if (!view || view.complete || view.revealedClose === null || prices.length === 0)
        return prices;

    return [...prices.slice(0, -1), view.revealedClose];
}

// The price a ticker readout should show mid-smear: the walked close, else the raw price.
export function overlayLastPrice(rawLastPrice: number, view: SmearFrameView | null): number {
    return view && !view.complete && view.revealedClose !== null ? view.revealedClose : rawLastPrice;
}
