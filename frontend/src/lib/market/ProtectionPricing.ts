export const PROTECTION_PRICE_STEP = 0.01;

export function roundPrice(value: number): number {
    return Math.round(value / PROTECTION_PRICE_STEP) * PROTECTION_PRICE_STEP;
}

export function clamp(value: number, min: number, max: number): number {
    return Math.min(Math.max(value, min), max);
}

export function deriveMark(bestBid: number | undefined, bestAsk: number | undefined, markPrice: number | undefined): number {
    if (markPrice !== undefined && markPrice > 0) return markPrice;
    if (bestBid !== undefined && bestAsk !== undefined) return roundPrice((bestBid + bestAsk) / 2);
    return bestBid ?? bestAsk ?? 100;
}

export function protectionReference(
    mark: number,
    positionQuantity: number,
    positionAverageCost: number | undefined,
): number {
    return positionQuantity > 0 && positionAverageCost !== undefined && positionAverageCost > 0
        ? positionAverageCost
        : mark;
}

export function pctFromReference(price: number, reference: number): number {
    if (reference <= 0) return 0;
    return ((price - reference) / reference) * 100;
}

export function formatPct(pct: number): string {
    const rounded = Math.round(pct * 10) / 10;
    if (rounded === 0) return "0.0%";
    return `${rounded > 0 ? "+" : ""}${rounded.toFixed(1)}%`;
}

export function defaultStopPrice(mark: number): number {
    return roundPrice(mark * 0.95);
}

export function defaultTakePrice(mark: number): number {
    return roundPrice(mark * 1.05);
}

export function stopBounds(mark: number): { min: number; max: number } {
    return {
        min: roundPrice(Math.max(PROTECTION_PRICE_STEP, mark * 0.7)),
        max: roundPrice(Math.max(PROTECTION_PRICE_STEP, mark * 0.99)),
    };
}

export function takeBounds(mark: number): { min: number; max: number } {
    return {
        min: roundPrice(mark * 1.01),
        max: roundPrice(mark * 1.3),
    };
}

export function limitBounds(mark: number): { min: number; max: number } {
    return {
        min: roundPrice(Math.max(PROTECTION_PRICE_STEP, mark * 0.85)),
        max: roundPrice(mark * 1.15),
    };
}
