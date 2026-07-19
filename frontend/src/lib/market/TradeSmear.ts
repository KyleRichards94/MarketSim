import type {SessionTick, TradeView} from "@/types/Sessions/MarketTick.ts";

// TRADE SMEAR — a presentation-only layer between the frame stream and everything that
// DISPLAYS trading activity (the tape, and via SmearChartOverlay the charts' forming candle).
//
// At slow tick rates a broadcast frame carries one whole engine tick, so the UI visibly
// "chunks": a burst of prints and a candle jump, then silence until the next frame. The smear
// spreads each frame's trades evenly across the wall-clock interval to the NEXT frame, so
// activity flows continuously at any pacing — volume per second falls with the tick rate, but
// the visual trading frequency doesn't.
//
// ISOLATION IS THE POINT: nothing here touches the price history cache or the chart
// components. Charts keep consuming raw series; SmearChartOverlay only re-shapes the LAST
// bucket of a series copy at render time from this module's frame view. Deleting the smear
// returns every consumer to raw frames without touching the cache or the charts.
//
// The classes are pure scheduling state (no React, no timers) so they stay unit-testable;
// the useSessionSmear hook owns the timers and re-renders.

// Below this frame interval the smear adds nothing the eye can see — reveal instantly.
const INSTANT_REVEAL_THRESHOLD_MS = 200;

// Reveal across this fraction of the frame interval, so the spread finishes just before the
// next frame lands rather than racing it.
const SMEAR_WINDOW_FRACTION = 0.9;

// Client mirror of the hub's broadcast floor (SessionHub.MinBroadcastIntervalMs) — frames
// never arrive faster than this, whatever the tick rate says.
const MIN_BROADCAST_INTERVAL_MS = 100;

// The tape's rolling retention, matching the history cache's recent-trades window.
const SMEAR_TAPE_CAPACITY = 40;

// Reveals happen in shared BATCHES (every symbol advances together on one clock) so a
// 12-instrument grid re-renders a handful of times per frame, not once per print.
const MAX_REVEAL_BATCHES = 10;
const MIN_BATCH_SPACING_MS = 120;

// What the current frame looks like mid-smear, for one instrument — the contract
// SmearChartOverlay consumes. `complete` means the frame is fully revealed (or had no
// trades): consumers should fall back to their raw data, which is byte-identical then.
export interface SmearFrameView {
    revealedTrades: TradeView[];
    revealedVolume: number;
    // The price the smear has walked to: the last revealed print, else the price the tape
    // ended the PREVIOUS frame on (so a forming candle holds steady instead of jumping to
    // the frame's final close before any print has shown). Null when no anchor exists yet.
    revealedClose: number | null;
    // The whole frame's print volume — lets an overlay subtract the raw bucket's already-
    // folded contribution and re-add the revealed part.
    frameVolume: number;
    complete: boolean;
}

// One instrument's smear state: the rolling revealed tape plus the current frame's
// not-yet-revealed remainder. A new frame flushes the remainder first — smearing may delay
// a print, never drop one.
export class TradeSmearBuffer {
    private Revealed: TradeView[];
    private FrameTrades: TradeView[] = [];
    private FrameRevealedCount = 0;
    private FrameVolume = 0;
    private FrameAnchorPrice: number | null = null;

    constructor(seedTrades: TradeView[]) {
        this.Revealed = seedTrades.slice(-SMEAR_TAPE_CAPACITY);
        this.FrameAnchorPrice = this.Revealed[this.Revealed.length - 1]?.price ?? null;
    }

    // Ingest one frame's prints. Any unrevealed remainder from the previous frame flushes
    // onto the tape first.
    beginFrame(trades: TradeView[]): void {
        this.revealUpTo(this.FrameTrades.length);
        this.FrameAnchorPrice = this.Revealed[this.Revealed.length - 1]?.price ?? null;
        this.FrameTrades = trades;
        this.FrameRevealedCount = 0;
        this.FrameVolume = trades.reduce((sum, trade) => sum + trade.quantity, 0);
    }

    // Advance the reveal to the given fraction [0..1] of the frame's prints.
    revealFraction(fraction: number): void {
        this.revealUpTo(Math.round(this.FrameTrades.length * Math.min(1, fraction)));
    }

    revealAll(): void {
        this.revealUpTo(this.FrameTrades.length);
    }

    // The tape as currently revealed, oldest first. A fresh array each call so React state
    // consumers see a new reference per reveal.
    tapeSnapshot(): TradeView[] {
        return [...this.Revealed];
    }

    frameView(): SmearFrameView {
        const revealedTrades = this.FrameTrades.slice(0, this.FrameRevealedCount);
        return {
            revealedTrades,
            revealedVolume: revealedTrades.reduce((sum, trade) => sum + trade.quantity, 0),
            revealedClose: revealedTrades[revealedTrades.length - 1]?.price ?? this.FrameAnchorPrice,
            frameVolume: this.FrameVolume,
            complete: this.FrameRevealedCount >= this.FrameTrades.length,
        };
    }

    private revealUpTo(targetCount: number): void {
        if (targetCount <= this.FrameRevealedCount)
            return;

        this.Revealed.push(...this.FrameTrades.slice(this.FrameRevealedCount, targetCount));
        this.FrameRevealedCount = targetCount;
        if (this.Revealed.length > SMEAR_TAPE_CAPACITY)
            this.Revealed.splice(0, this.Revealed.length - SMEAR_TAPE_CAPACITY);
    }
}

// The whole session's smear: one buffer per instrument, all advanced on one shared batch
// clock so every tape and forming candle moves in step.
export class SessionTradeSmear {
    private readonly BuffersBySymbol = new Map<string, TradeSmearBuffer>();
    private readonly SeedTradesFor: (symbol: string) => TradeView[];
    private FrameKey: string | null = null;

    // seedTradesFor pre-fills a symbol's tape the first time it appears (a late joiner's
    // modal should not open onto a blank tape).
    constructor(seedTradesFor: (symbol: string) => TradeView[]) {
        this.SeedTradesFor = seedTradesFor;
    }

    // Ingest one broadcast frame for every instrument. Returns the shared reveal schedule as
    // delays in ms from now — empty when the frame was revealed instantly (fast pacing) or was
    // already ingested. The caller owns turning delays into timers and calling revealFraction.
    ingestFrame(frame: SessionTick): number[] {
        const frameKey = frame.simTime;
        if (frameKey === this.FrameKey)
            return [];
        this.FrameKey = frameKey;

        for (const instrument of frame.instruments)
            this.bufferFor(instrument.symbol).beginFrame(instrument.trades);

        const frameIntervalMs = Math.max(frame.tickRateMs, MIN_BROADCAST_INTERVAL_MS);
        if (frameIntervalMs <= INSTANT_REVEAL_THRESHOLD_MS) {
            this.revealFraction(1);
            return [];
        }

        const smearWindowMs = frameIntervalMs * SMEAR_WINDOW_FRACTION;
        const batchCount = Math.max(1, Math.min(MAX_REVEAL_BATCHES, Math.floor(smearWindowMs / MIN_BATCH_SPACING_MS)));
        return Array.from({length: batchCount}, (_, batchIndex) => ((batchIndex + 1) / batchCount) * smearWindowMs);
    }

    revealFraction(fraction: number): void {
        for (const buffer of this.BuffersBySymbol.values())
            buffer.revealFraction(fraction);
    }

    tapeFor(symbol: string): TradeView[] {
        return this.BuffersBySymbol.get(symbol)?.tapeSnapshot() ?? [];
    }

    frameViewFor(symbol: string): SmearFrameView | null {
        return this.BuffersBySymbol.get(symbol)?.frameView() ?? null;
    }

    private bufferFor(symbol: string): TradeSmearBuffer {
        let buffer = this.BuffersBySymbol.get(symbol);
        if (!buffer) {
            buffer = new TradeSmearBuffer(this.SeedTradesFor(symbol));
            this.BuffersBySymbol.set(symbol, buffer);
        }
        return buffer;
    }
}
