import { useEffect, useRef } from "react";

// A candlestick chart drawn on a raw <canvas> (no charting library). Renders pre-aggregated
// OHLC candles — bucketing lives in the price history cache (lib/market/PriceHistoryCache.ts)
// so there is exactly one aggregation implementation. Draws a thin high-low wick with a thicker
// open-close body, cyan when the candle closed up and raspberry when it closed down. Fills its
// container's width, renders at device-pixel resolution, and autoscales to the visible candles'
// own high/low range. The same component serves the small grid cards and the trading modal —
// only height differs.
export interface Candle {
    open: number;
    high: number;
    low: number;
    close: number;
}

interface CandlestickChartProps {
    candles: Candle[];
    height?: number;
    mouseEnabled?: boolean;
}

// MarketLab palette: Dark Cyan up, Raspberry down (see styles/theme.css tokens).
const RISING_COLOR = "#139D9B";
const FALLING_COLOR = "#D62246";

export function CandlestickChart({ candles, height = 56 }: CandlestickChartProps) {
    const canvasRef = useRef<HTMLCanvasElement>(null);

    useEffect(() => {
        const _Canvas = canvasRef.current;
        if (!_Canvas) return;

        const _Context = _Canvas.getContext("2d");
        if (!_Context) return;

        // Fill the laid-out width; re-measured on every candles change so it tracks resizes.
        const _Width = _Canvas.clientWidth;
        if (_Width === 0) return;

        const _PixelRatio = window.devicePixelRatio || 1;
        _Canvas.width = _Width * _PixelRatio;
        _Canvas.height = height * _PixelRatio;
        _Context.setTransform(_PixelRatio, 0, 0, _PixelRatio, 0, 0);
        _Context.clearRect(0, 0, _Width, height);

        if (candles.length === 0) return;

        const _LowestPrice = Math.min(...candles.map(candle => candle.low));
        const _HighestPrice = Math.max(...candles.map(candle => candle.high));
        const _PriceRange = _HighestPrice - _LowestPrice || 1;
        const _VerticalPadding = 3;
        const _PlotHeight = height - _VerticalPadding * 2;

        const _PriceToY = (price: number) =>
            _VerticalPadding + _PlotHeight - ((price - _LowestPrice) / _PriceRange) * _PlotHeight;

        const _SlotWidth = _Width / candles.length;
        const _BodyWidth = Math.max(2, _SlotWidth * 0.6);

        candles.forEach((candle, _CandleIndex) => {
            const _CentreX = _CandleIndex * _SlotWidth + _SlotWidth / 2;
            const _Color = candle.close >= candle.open ? RISING_COLOR : FALLING_COLOR;

            // Wick: the full high-low travel of the bucket.
            _Context.strokeStyle = _Color;
            _Context.lineWidth = 1;
            _Context.beginPath();
            _Context.moveTo(_CentreX, _PriceToY(candle.high));
            _Context.lineTo(_CentreX, _PriceToY(candle.low));
            _Context.stroke();

            // Body: open -> close, at least 1px tall so dojis stay visible.
            const _BodyTop = _PriceToY(Math.max(candle.open, candle.close));
            const _BodyBottom = _PriceToY(Math.min(candle.open, candle.close));
            const _BodyHeight = Math.max(1, _BodyBottom - _BodyTop);

            _Context.fillStyle = _Color;
            _Context.fillRect(_CentreX - _BodyWidth / 2, _BodyTop, _BodyWidth, _BodyHeight);
        });
    }, [candles, height]);

    return <canvas ref={canvasRef} style={{ width: "100%", height, display: "block" }} />
}
