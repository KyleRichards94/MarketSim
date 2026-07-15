// Mirrors MarketSimApi.Application.Simulation.Trading.PlayerOrderView, streamed to the
// OWNING user only on the "OrderUpdate" hub event whenever an order's state advances.
// Player orders trade in the SAME book as the bots — they consume liquidity, rest as real
// depth, and move price — so an order can keep filling ticks after placement; each advance
// re-sends this view. placedAtTick/completedAtTick pin the lifecycle to the session timeline.

export type PlayerOrderSide = "Buy" | "Sell";

export type PlayerOrderType = "Market" | "Limit" | "StopLoss" | "TakeProfit";

export type PlayerOrderStatus = "Working" | "Filled" | "PartiallyFilled" | "Cancelled" | "Rejected";

export interface PlayerOrderView {
    orderID: string;
    symbol: string;
    side: PlayerOrderSide;
    type: PlayerOrderType;
    status: PlayerOrderStatus;
    quantity: number;
    filledQuantity: number;
    averageFillPrice: number | null;
    limitPrice: number | null;
    triggerPrice: number | null;
    reason: string | null;
    placedAtTick: number;
    placedSimTime: string;
    completedAtTick: number | null;
    completedSimTime: string | null;
}

// The PlaceOrder hub call's wire shape (enums as strings; the server validates).
export interface PlaceOrderRequest {
    symbol: string;
    side: PlayerOrderSide;
    type: PlayerOrderType;
    quantity: number;
    limitPrice?: number | null;
    triggerPrice?: number | null;
}
