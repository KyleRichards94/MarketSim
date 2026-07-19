import type {TradeView} from "@/types/Sessions/MarketTick.ts";

// TRADE SMEAR — a presentation-only layer between the frame stream and the trade tape.
//
// At slow tick rates a broadcast frame carries one whole engine tick, so the tape visibly
// "chunks": a burst of prints, then silence until the next frame. This buffer spreads a
// frame's trades evenly across the wall-clock interval to the NEXT frame, so the tape flows
// continuously at any pacing — volume per second falls with the tick rate, but the visual
// trading frequency doesn't.
//
// ISOLATION IS THE POINT: this class never touches the price history cache, the chart
// series, or anything else the charts are built from. Charts keep consuming raw frames; the
// smear only shapes the order the tape REVEALS already-final prints in. Deleting this file
// and feeding the tape raw trades again must always be a two-line revert.
//
// The class is pure scheduling state (no React, no timers) so it stays unit-testable; the
// useSmearedTradeTape hook owns the timers and re-renders.

// Below this frame interval the smear adds nothing the eye can see — reveal instantly.
const INSTANT_REVEAL_THRESHOLD_MS = 200;

// Reveal across this fraction of the frame interval, so the tape finishes its spread just
// before the next frame lands rather than racing it.
const SMEAR_WINDOW_FRACTION = 0.9;

// Client mirror of the hub's broadcast floor (SessionHub.MinBroadcastIntervalMs) — frames
// never arrive faster than this, whatever the tick rate says.
const MIN_BROADCAST_INTERVAL_MS = 100;

// The tape's rolling retention, matching the history cache's recent-trades window.
const SMEAR_TAPE_CAPACITY = 40;

export class TradeSmearBuffer {
    // Prints the tape currently shows (oldest first) and the current frame's not-yet-revealed
    // remainder. A new frame flushes any remainder first — smearing may delay a print, never
    // drop one.
    private Revealed: TradeView[];
    private Pending: TradeView[] = [];
    private FrameKey: string | null = null;

    constructor(seedTrades: TradeView[]) {
        this.Revealed = seedTrades.slice(-SMEAR_TAPE_CAPACITY);
    }

    // Ingest one broadcast frame's prints for one instrument. Returns the reveal schedule as
    // delays in ms from now — empty when everything was revealed instantly (fast pacing, no
    // trades, or a frame already ingested). The caller owns turning delays into timers.
    beginFrame(frameKey: string, trades: TradeView[], tickRateMs: number): number[] {
        if (frameKey === this.FrameKey)
            return [];

        this.FrameKey = frameKey;
        this.flushPending();

        if (trades.length === 0)
            return [];

        const frameIntervalMs = Math.max(tickRateMs, MIN_BROADCAST_INTERVAL_MS);
        if (frameIntervalMs <= INSTANT_REVEAL_THRESHOLD_MS) {
            this.appendRevealed(trades);
            return [];
        }

        this.Pending = [...trades];
        const smearWindowMs = frameIntervalMs * SMEAR_WINDOW_FRACTION;
        return trades.map((_, printIndex) => ((printIndex + 1) / trades.length) * smearWindowMs);
    }

    // Move the next pending print onto the tape. Returns false once the frame is spent.
    revealNext(): boolean {
        const nextPrint = this.Pending.shift();
        if (nextPrint === undefined)
            return false;

        this.appendRevealed([nextPrint]);
        return true;
    }

    // The tape as currently revealed, oldest first. A fresh array each call so React state
    // consumers see a new reference per reveal.
    snapshot(): TradeView[] {
        return [...this.Revealed];
    }

    private flushPending(): void {
        if (this.Pending.length === 0)
            return;

        this.appendRevealed(this.Pending);
        this.Pending = [];
    }

    private appendRevealed(trades: TradeView[]): void {
        this.Revealed.push(...trades);
        if (this.Revealed.length > SMEAR_TAPE_CAPACITY)
            this.Revealed.splice(0, this.Revealed.length - SMEAR_TAPE_CAPACITY);
    }
}
