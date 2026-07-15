import {useEffect, useRef} from "react";

// A tiny line chart of a value's recent movement, drawn on a raw <canvas> (no charting library).
// Fills its container's width; autoscales to the series' own min/max, so it shows the *shape* of
// the move regardless of price level, and colours itself green/red by whether the series ended
// above or below where it started.
interface SparklineProps {
    values: number[];
    height?: number;
    // Override the trend-based colour (e.g. to match a shock direction). Optional.
    color?: string;
}

export function Sparkline({values, height = 36, color}: SparklineProps) {
    const canvasRef = useRef<HTMLCanvasElement>(null);

    useEffect(() => {
        const _Canvas = canvasRef.current;
        if (!_Canvas) return;

        const _Context = _Canvas.getContext("2d");
        if (!_Context) return;

        // Fill the laid-out width; re-measured on every values change so it tracks container resizes.
        const _Width = _Canvas.clientWidth;
        if (_Width === 0) return;

        // Render at device-pixel resolution so the line stays crisp on high-DPI screens.
        const _PixelRatio = window.devicePixelRatio || 1;
        _Canvas.width = _Width * _PixelRatio;
        _Canvas.height = height * _PixelRatio;
        _Context.setTransform(_PixelRatio, 0, 0, _PixelRatio, 0, 0);
        _Context.clearRect(0, 0, _Width, height);

        if (values.length < 2) return;

        const _LowestValue = Math.min(...values);
        const _HighestValue = Math.max(...values);
        const _ValueRange = _HighestValue - _LowestValue || 1;
        const _VerticalPadding = 3;
        const _PlotHeight = height - _VerticalPadding * 2;
        const _HorizontalStep = _Width / (values.length - 1);

        const _PriceToY = (value: number) =>
            _VerticalPadding + _PlotHeight - ((value - _LowestValue) / _ValueRange) * _PlotHeight;

        // MarketLab palette: Dark Cyan up, Raspberry down (see styles/theme.css tokens).
        const _IsRising = values[values.length - 1] >= values[0];
        const _LineColor = color ?? (_IsRising ? "#139D9B" : "#D62246");

        _Context.beginPath();
        values.forEach((value, _PointIndex) => {
            const _X = _PointIndex * _HorizontalStep;
            const _Y = _PriceToY(value);
            if (_PointIndex === 0)
                _Context.moveTo(_X, _Y);
            else
                _Context.lineTo(_X, _Y);
        });

        _Context.strokeStyle = _LineColor;
        _Context.lineWidth = 1.5;
        _Context.lineJoin = "round";
        _Context.stroke();
    }, [values, height, color]);

    return <canvas ref={canvasRef} style={{width: "100%", height, display: "block"}}/>;
}
