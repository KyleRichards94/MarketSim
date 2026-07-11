import {useEffect, useRef} from "react";

// A compact candlestick chart drawn on a raw <canvas> (no charting library). Buckets a series
// of tick prices into OHLC candles (open = first tick in bucket, close = last, high/low = the
// extremes), draws a thin high-low wick with a thicker open-close body, green when the candle
// closed up and red when it closed down. Fills its container's width, renders at device-pixel
// resolution, and autoscales to the visible candles' own high/low range. The newest, still
// partially-filled bucket is drawn as a forming candle.
interface CandlestickChartProps {
    values: number[];
    height?: number;
    // How many tick prices aggregate into one candle.
    ticksPerCandle?: number;
}

interface Candle {
    open: number;
    high: number;
    low: number;
    close: number;
}

const RISING_COLOR = "#4ade80";
const FALLING_COLOR = "#f87171";

export function CandlestickChart({values, height = 56, ticksPerCandle = 4}: CandlestickChartProps) {
    const canvasRef = useRef<HTMLCanvasElement>(null);

    useEffect(() => {
        const _Canvas = canvasRef.current;
        if (!_Canvas) return;

        const _Context = _Canvas.getContext("2d");
        if (!_Context) return;

        // Fill the laid-out width; re-measured on every values change so it tracks resizes.
        const _Width = _Canvas.clientWidth;
        if (_Width === 0) return;

        const _PixelRatio = window.devicePixelRatio || 1;
        _Canvas.width = _Width * _PixelRatio;
        _Canvas.height = height * _PixelRatio;
        _Context.setTransform(_PixelRatio, 0, 0, _PixelRatio, 0, 0);
        _Context.clearRect(0, 0, _Width, height);

        const _Candles = bucketIntoCandles(values, ticksPerCandle);
        if (_Candles.length === 0) return;

        const _LowestPrice = Math.min(..._Candles.map(candle => candle.low));
        const _HighestPrice = Math.max(..._Candles.map(candle => candle.high));
        const _PriceRange = _HighestPrice - _LowestPrice || 1;
        const _VerticalPadding = 3;
        const _PlotHeight = height - _VerticalPadding * 2;

        const _PriceToY = (price: number) =>
            _VerticalPadding + _PlotHeight - ((price - _LowestPrice) / _PriceRange) * _PlotHeight;

        const _SlotWidth = _Width / _Candles.length;
        const _BodyWidth = Math.max(2, _SlotWidth * 0.6);

        _Candles.forEach((candle, _CandleIndex) => {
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
    }, [values, height, ticksPerCandle]);

    return <canvas ref={canvasRef} style={{width: "100%", height, display: "block"}}/>;
}

// Aggregate raw tick prices into OHLC buckets, oldest first. The final bucket may hold fewer
// than ticksPerCandle prices — that's the candle still forming on the live edge.
function bucketIntoCandles(values: number[], ticksPerCandle: number): Candle[] {
    const candles: Candle[] = [];

    for (let bucketStart = 0; bucketStart < values.length; bucketStart += ticksPerCandle) {
        const bucketPrices = values.slice(bucketStart, bucketStart + ticksPerCandle);
        if (bucketPrices.length === 0) continue;

        candles.push({
            open: bucketPrices[0],
            high: Math.max(...bucketPrices),
            low: Math.min(...bucketPrices),
            close: bucketPrices[bucketPrices.length - 1],
        });
    }

    return candles;
}
