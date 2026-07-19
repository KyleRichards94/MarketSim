import type { MarketTick, SessionTick, SessionWarmup, TradeView } from "@/types/Sessions/MarketTick.ts";
import type { TimeframeOption } from "@/lib/market/Timeframes.ts";

// ============================================================================
// Client-side per-session price history.
//
// The hub only streams the live frame, so the client is responsible for remembering the past.
// Every received frame is flattened into a bucket-shaped sample and fanned out to:
//   - a raw rolling queue (one sample per frame, capped) for the finest view, and
//   - consolidation levels that fold samples into fixed-width OHLCV buckets (20 → 100 ticks).
// The 100-tick level is unbounded and therefore holds the session's full lifetime; the finer
// levels are capped rings. Even a 15-minute session at the fastest pacing (25ms/tick ≈ 36,000
// ticks) costs only ~720 lifetime buckets per instrument, so memory stays trivial.
//
// Modal timeframes each pick a consolidation width (see Timeframes.ts). The full session is
// rendered at that resolution, merging adjacent buckets only when the point count exceeds
// MAX_CHART_POINTS.
// ============================================================================

// One chart-ready OHLCV bucket. Tick indices are cumulative engine ticks across the session
// (frames coalesce several engine ticks, so endTick - startTick may exceed one).
export interface PriceBucket {
    startTick: number;
    endTick: number;
    simTimeEnd: number; // epoch ms on the simulation clock
    open: number;
    high: number;
    low: number;
    close: number;
    volume: number;
}

// What a chart renders: the visible buckets plus the effective consolidation, so the UI can
// caption the resolution honestly (it may be coarser than the level after merging).
export interface ChartSeries {
    buckets: PriceBucket[];
    ticksPerBucket: number;
}

// Raw queue capacity — the "single tick" cache, one sample per received frame.
const RAW_SAMPLE_CAPACITY = 256;

// The consolidation ladder — one level per modal timeframe zoom (see Timeframes.ts).
// maxBuckets on the finer levels keeps the per-session footprint bounded; Infinity on the
// 100-tick level makes it the lifetime record.
const CONSOLIDATION_LEVELS: ReadonlyArray<{ ticksPerBucket: number; maxBuckets: number }> = [
    { ticksPerBucket: 20, maxBuckets: 512 },
    { ticksPerBucket: 36, maxBuckets: 512 },
    { ticksPerBucket: 52, maxBuckets: 512 },
    { ticksPerBucket: 68, maxBuckets: 512 },
    { ticksPerBucket: 84, maxBuckets: 512 },
    { ticksPerBucket: 100, maxBuckets: Infinity },
];

// The densest series any chart is asked to draw; beyond this adjacent buckets are merged.
const MAX_CHART_POINTS = 256;

// How many trade prints the modal's live feed remembers per instrument.
const RECENT_TRADE_CAPACITY = 40;

// Fold a newer sample into an accumulating bucket (classic OHLC aggregation).
function foldInto(accumulator: PriceBucket, sample: PriceBucket): void {
    accumulator.endTick = sample.endTick;
    accumulator.simTimeEnd = sample.simTimeEnd;
    accumulator.high = Math.max(accumulator.high, sample.high);
    accumulator.low = Math.min(accumulator.low, sample.low);
    accumulator.close = sample.close;
    accumulator.volume += sample.volume;
}

// Collapse a series N:1 (used when a window holds more buckets than a chart should draw).
function mergeBuckets(buckets: PriceBucket[], groupSize: number): PriceBucket[] {
    const _Merged: PriceBucket[] = [];

    for (let _GroupStart = 0; _GroupStart < buckets.length; _GroupStart += groupSize) {
        const _Accumulator = { ...buckets[_GroupStart] };
        for (const _Member of buckets.slice(_GroupStart + 1, _GroupStart + groupSize))
            foldInto(_Accumulator, _Member);
        _Merged.push(_Accumulator);
    }

    return _Merged;
}

// One consolidation level: folds incoming samples into fixed tick-width buckets and keeps at
// most MaxBuckets sealed ones. The newest bucket stays "forming" until its tick span fills.
class BucketSeries {
    public readonly TicksPerBucket: number;
    private readonly MaxBuckets: number;
    private readonly SealedBuckets: PriceBucket[] = [];
    private FormingBucket: PriceBucket | null = null;

    constructor(ticksPerBucket: number, maxBuckets: number) {
        this.TicksPerBucket = ticksPerBucket;
        this.MaxBuckets = maxBuckets;
    }

    append(sample: PriceBucket): void {
        if (this.FormingBucket === null)
            this.FormingBucket = { ...sample };
        else
            foldInto(this.FormingBucket, sample);

        if (this.FormingBucket.endTick - this.FormingBucket.startTick >= this.TicksPerBucket) {
            this.SealedBuckets.push(this.FormingBucket);
            this.FormingBucket = null;

            if (this.SealedBuckets.length > this.MaxBuckets)
                this.SealedBuckets.splice(0, this.SealedBuckets.length - this.MaxBuckets);
        }
    }

    // Sealed buckets plus the live forming edge, oldest first.
    snapshot(): PriceBucket[] {
        return this.FormingBucket
            ? [...this.SealedBuckets, this.FormingBucket]
            : [...this.SealedBuckets];
    }
}

// Everything the cache remembers about one ticker: the raw frame queue, every consolidation
// level, and the rolling trade feed. PreviousClose threads each sample's open from the prior
// frame so candles stay continuous across bucket boundaries.
class InstrumentHistory {
    readonly RawSamples: PriceBucket[] = [];
    readonly Levels: BucketSeries[] =
        CONSOLIDATION_LEVELS.map(level => new BucketSeries(level.ticksPerBucket, level.maxBuckets));
    readonly RecentTrades: TradeView[] = [];
    private PreviousClose: number | null = null;

    appendFrame(instrument: MarketTick, endTick: number, tickSpan: number, simTimeMs: number): void {
        this.appendSample(this.buildSample(instrument, endTick, tickSpan, simTimeMs));

        this.RecentTrades.push(...instrument.trades);
        if (this.RecentTrades.length > RECENT_TRADE_CAPACITY)
            this.RecentTrades.splice(0, this.RecentTrades.length - RECENT_TRADE_CAPACITY);
    }

    // A pre-game warm-up tick: same fold path as live frames, so seeded history and streamed
    // history are indistinguishable to every consumer. Open threads from the prior close.
    appendWarmupTick(close: number, high: number, low: number, volume: number, endTick: number, simTimeMs: number): void {
        this.appendSample({
            startTick: endTick - 1,
            endTick: endTick,
            simTimeEnd: simTimeMs,
            open: this.PreviousClose ?? close,
            high: high,
            low: low,
            close: close,
            volume: volume,
        });
    }

    // THE one ingestion path: raw queue, every consolidation level, and the close thread.
    private appendSample(sample: PriceBucket): void {
        this.RawSamples.push(sample);
        if (this.RawSamples.length > RAW_SAMPLE_CAPACITY)
            this.RawSamples.splice(0, this.RawSamples.length - RAW_SAMPLE_CAPACITY);

        for (const _Level of this.Levels)
            _Level.append(sample);

        this.PreviousClose = sample.close;
    }

    // The finest-first resolution ladder the chart selector walks: the raw queue behaves as a
    // one-tick pseudo-level ahead of the consolidation levels.
    resolutionLadder(): Array<{ ticksPerBucket: number; buckets: PriceBucket[] }> {
        return [
            { ticksPerBucket: 1, buckets: [...this.RawSamples] },
            ...this.Levels.map(level => ({ ticksPerBucket: level.TicksPerBucket, buckets: level.snapshot() })),
        ];
    }

    // A frame may coalesce several engine ticks, so high/low mine the frame's trade prints —
    // otherwise intra-frame travel would vanish into a single lastPrice.
    private buildSample(instrument: MarketTick, endTick: number, tickSpan: number, simTimeMs: number): PriceBucket {
        const _TradePrices = instrument.trades.map(trade => trade.price);
        const _TradeVolume = instrument.trades.reduce((sum, trade) => sum + trade.quantity, 0);

        return {
            startTick: endTick - tickSpan,
            endTick: endTick,
            simTimeEnd: simTimeMs,
            open: this.PreviousClose ?? instrument.lastPrice,
            high: Math.max(instrument.lastPrice, ..._TradePrices),
            low: Math.min(instrument.lastPrice, ..._TradePrices),
            close: instrument.lastPrice,
            volume: _TradeVolume,
        };
    }
}

// The per-session cache: one InstrumentHistory per ticker, fed a SessionTick frame at a time.
// Owned by useSessionStream (a fresh instance per session) and read by cards and the modal.
export class SessionHistoryCache {
    private readonly InstrumentHistories = new Map<string, InstrumentHistory>();
    private TotalTicks = 0;

    appendFrame(frame: SessionTick): void {
        const _SimTimeMs = Date.parse(frame.simTime);
        const _TickSpan = Math.max(1, frame.ticksCovered);

        this.TotalTicks += _TickSpan;

        for (const _Instrument of frame.instruments)
            this.instrumentHistory(_Instrument.symbol)
                .appendFrame(_Instrument, this.TotalTicks, _TickSpan, _SimTimeMs);
    }

    // Pre-seed the cache with the server's fast-tracked warm-up (the pre-game history every
    // joiner receives before live ticks). Each warm-up tick folds through the exact same path
    // as a live frame, so market open continues one unbroken timeline at tick tickCount + 1.
    // Must run before any appendFrame — the stream hook gates ticks on warm-up arrival.
    seedWarmup(warmup: SessionWarmup): void {
        if (this.TotalTicks > 0) return; // live frames already flowed; never rewrite history

        const _SimStartMs = Date.parse(warmup.simStartTime);
        const _SpanMs = warmup.simSpanPerTickSeconds * 1000;

        for (const _Instrument of warmup.instruments) {
            const _History = this.instrumentHistory(_Instrument.symbol);
            for (let _TickIndex = 0; _TickIndex < warmup.tickCount; _TickIndex++)
                _History.appendWarmupTick(
                    _Instrument.closes[_TickIndex],
                    _Instrument.highs[_TickIndex],
                    _Instrument.lows[_TickIndex],
                    _Instrument.volumes[_TickIndex],
                    _TickIndex + 1,
                    _SimStartMs + (_TickIndex + 1) * _SpanMs);
        }

        // The warm-up states the opening sim time — live frames continue the tick count from here.
        this.TotalTicks = warmup.tickCount;
    }

    private instrumentHistory(symbol: string): InstrumentHistory {
        let _History = this.InstrumentHistories.get(symbol);
        if (!_History) {
            _History = new InstrumentHistory();
            this.InstrumentHistories.set(symbol, _History);
        }
        return _History;
    }

    // Rolling recent closes for the card sparklines, oldest first.
    recentPrices(symbol: string, count: number): number[] {
        const _History = this.InstrumentHistories.get(symbol);
        return _History ? _History.RawSamples.slice(-count).map(sample => sample.close) : [];
    }

    // The newest buckets of a named consolidation level — feeds the card candle view.
    recentBuckets(symbol: string, ticksPerBucket: number, count: number): PriceBucket[] {
        const _History = this.InstrumentHistories.get(symbol);
        const _Level = _History?.Levels.find(level => level.TicksPerBucket === ticksPerBucket);
        return _Level ? _Level.snapshot().slice(-count) : [];
    }

    // Rolling trade prints for the modal's live feed, oldest first.
    recentTrades(symbol: string): TradeView[] {
        return this.InstrumentHistories.get(symbol)?.RecentTrades ?? [];
    }

    // Resolve a timeframe to a drawable series at its fixed ticks-per-candle, spanning the
    // full session and merging down only when the bucket count exceeds MAX_CHART_POINTS.
    chartSeries(symbol: string, timeframe: TimeframeOption): ChartSeries {
        const _History = this.InstrumentHistories.get(symbol);
        if (!_History || this.TotalTicks === 0)
            return { buckets: [], ticksPerBucket: timeframe.ticksPerCandle };

        const _Level = _History.Levels.find(level => level.TicksPerBucket === timeframe.ticksPerCandle);
        if (!_Level)
            return { buckets: [], ticksPerBucket: timeframe.ticksPerCandle };

        return windowSeries(_Level.snapshot(), 0, timeframe.ticksPerCandle);
    }
}

// Slice a level to the visible window, merging adjacent buckets when the slice is over-dense.
function windowSeries(buckets: PriceBucket[], windowStartTick: number, ticksPerBucket: number): ChartSeries {
    let _Visible = buckets.filter(bucket => bucket.endTick > windowStartTick);
    let _EffectiveTicksPerBucket = ticksPerBucket;

    if (_Visible.length > MAX_CHART_POINTS) {
        const _GroupSize = Math.ceil(_Visible.length / MAX_CHART_POINTS);
        _Visible = mergeBuckets(_Visible, _GroupSize);
        _EffectiveTicksPerBucket *= _GroupSize;
    }

    return { buckets: _Visible, ticksPerBucket: _EffectiveTicksPerBucket };
}
