const VERTICAL_PADDING = 3;

export interface ChartScale {
    priceMin: number;
    priceMax: number;
    priceToY: (price: number) => number;
    yToPrice: (y: number) => number;
}

export function buildChartScale(prices: number[], height: number): ChartScale | null {
    if (prices.length === 0 || height <= VERTICAL_PADDING * 2) return null;

    const priceMin = Math.min(...prices);
    const priceMax = Math.max(...prices);
    const priceRange = priceMax - priceMin || 1;
    const plotHeight = height - VERTICAL_PADDING * 2;

    return {
        priceMin,
        priceMax,
        priceToY: (price: number) =>
            VERTICAL_PADDING + plotHeight - ((price - priceMin) / priceRange) * plotHeight,
        yToPrice: (y: number) =>
            priceMin + ((VERTICAL_PADDING + plotHeight - y) / plotHeight) * priceRange,
    };
}
