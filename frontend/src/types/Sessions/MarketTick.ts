// Mirrors the backend MarketSimApi.Application.Simulation records broadcast on the
// "SessionTick" hub event. Property names are camelCase to match SignalR's JSON serialization.

export type OrderSide = "Buy" | "Sell";
export type OrderType = "Market" | "Limit" | "Stop";
export type ShockDirection = "Bullish" | "Bearish";

export interface OrderView {
    id: number;
    botId: string;
    side: OrderSide;
    price: number;
    quantity: number;
}

export interface TradeView {
    price: number;
    quantity: number;
    aggressorSide: OrderSide;
    executedAt: string;
}

export interface PriceLevelView {
    price: number;
    quantity: number;
}

// The live article + shock metadata for a ticker under an active news shock (Phase 3 renders
// the full article; for now the grid shows a compact indicator). Placeholders are pre-resolved
// server-side. Arrives only on the stream — the client never fetches news events at runtime.
export interface ActiveShockView {
    headline: string;
    details: string;
    forecasts: string;
    expertOpinions: string;
    direction: ShockDirection;
    magnitude: number;
    durationSeconds: number;
    remainingSeconds: number;
    flowOn: Record<string, number>;
}

// One instrument's snapshot within a session frame.
export interface MarketTick {
    symbol: string;
    sector: string;
    lastPrice: number;
    newOrders: OrderView[];
    trades: TradeView[];
    bids: PriceLevelView[];
    asks: PriceLevelView[];
    activeShock: ActiveShockView | null;
}

// One broadcast frame: the simulation clock, the session's current tick rate (wall ms between
// engine ticks), how many engine ticks this frame coalesces (the hub bounds the wire rate, so
// a fast tick rate means chunkier frames, not more of them), and every instrument.
export interface SessionTick {
    simTime: string;
    tickRateMs: number;
    ticksCovered: number;
    instruments: MarketTick[];
}

// A progress beat broadcast while the server fast-tracks the pre-game warm-up ("SessionLoadProgress").
export interface SessionLoadProgress {
    percent: number;
    stage: string;
    ticksCompleted: number;
    totalTicks: number;
}

// One instrument's pre-game series, index-aligned across the four arrays (element i = warm-up
// tick i+1).
export interface InstrumentWarmup {
    symbol: string;
    sector: string;
    closes: number[];
    highs: number[];
    lows: number[];
    volumes: number[];
}

// The pre-game history every joiner receives once ("SessionWarmup") before live ticks count:
// the fast-tracked warm-up reduced to per-tick OHLCV samples, plus the determinism digest —
// two sessions from the same seed must present the same value.
export interface SessionWarmup {
    simStartTime: string;
    simOpenTime: string;
    simSpanPerTickSeconds: number;
    tickCount: number;
    digest: string;
    instruments: InstrumentWarmup[];
}
