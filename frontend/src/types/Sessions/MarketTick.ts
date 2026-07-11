// Mirrors the backend MarketSimApi.Application.Simulation records broadcast on the
// "SessionTick" hub event. Property names are camelCase to match SignalR's JSON serialization.

export interface OrderView {
    id: number;
    botId: string;
    side: string; // "Buy" | "Sell"
    price: number;
    quantity: number;
}

export interface TradeView {
    price: number;
    quantity: number;
    aggressorSide: string; // "Buy" | "Sell"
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
    direction: string; // "Bullish" | "Bearish"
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

// The whole session for one tick: the simulation clock, the active speed dial, and every
// instrument (the 4x3 grid).
export interface SessionTick {
    simTime: string;
    speedLevel: number;
    speedLabel: string;
    instruments: MarketTick[];
}
