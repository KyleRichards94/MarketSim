import type {PlayerOrderView} from "@/types/Sessions/Orders.ts";

export const TICKET_QTY_MIN = 1;
export const MAX_ORDER_QUANTITY = 100_000;

// portfolio.cash includes escrow; subtract working buy reservations so the ticket slider
// tops out at what a new buy could actually afford.
export function availableCash(
    totalCash: number,
    orders: PlayerOrderView[],
    reservePriceForSymbol: (symbol: string) => number,
): number {
    const escrow = orders
        .filter(order => order.side === "Buy" && order.status === "Working")
        .reduce((sum, order) => {
            const remaining = order.quantity - order.filledQuantity;
            if (remaining <= 0) return sum;
            const reservePrice = order.limitPrice ?? reservePriceForSymbol(order.symbol);
            return sum + reservePrice * remaining;
        }, 0);

    return Math.max(0, totalCash - escrow);
}

export function maxBuyQuantity(freeCash: number, buyPrice: number): number {
    if (buyPrice <= 0 || freeCash <= 0) return 0;
    return Math.min(MAX_ORDER_QUANTITY, Math.floor(freeCash / buyPrice));
}
