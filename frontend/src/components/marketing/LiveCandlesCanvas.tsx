import {useEffect, useRef} from "react";

// A self-contained, purely decorative candlestick tape for the landing hero. The price path is a
// Brownian walk dressed up with stochastic (clustering) volatility and rare fat-tail jumps, so it
// looks like a real, moody market rather than clean random noise. No live data — it sits behind
// the frosted-glass panel and just needs to feel alive. Honours prefers-reduced-motion.
type Candle = {open: number; high: number; low: number; close: number};

const MAX_CANDLES = 96;
const CANDLE_MS = 170; // fast pace: a fresh candle roughly six times a second

// Bright variants of the theme's up/down so the candles read through a heavy blur.
const UP_BODY = "#3ee0cf";
const DOWN_BODY = "#ff5d7d";
const UP_WICK = "rgba(62, 224, 207, 0.72)";
const DOWN_WICK = "rgba(255, 93, 125, 0.72)";

export function LiveCandlesCanvas({className = "ml-candles-canvas"}: {className?: string} = {}) {
    const canvasRef = useRef<HTMLCanvasElement | null>(null);

    useEffect(() => {
        const canvasEl = canvasRef.current;
        if (!canvasEl) return;
        const paint = canvasEl.getContext("2d");
        if (!paint) return;
        // Non-null aliases: TS won't carry the guards' narrowing into the nested draw/resize closures.
        const view: HTMLCanvasElement = canvasEl;
        const ctx: CanvasRenderingContext2D = paint;

        const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

        // Box–Muller standard normal, caching the spare deviate each pair produces.
        let spare: number | null = null;
        function standardNormal(): number {
            if (spare !== null) {
                const value = spare;
                spare = null;
                return value;
            }
            let u = 0;
            let v = 0;
            while (u === 0) u = Math.random();
            while (v === 0) v = Math.random();
            const magnitude = Math.sqrt(-2 * Math.log(u));
            spare = magnitude * Math.sin(2 * Math.PI * v);
            return magnitude * Math.cos(2 * Math.PI * v);
        }

        const candles: Candle[] = [];
        let price = 100;
        let volatility = 1.0; // mean-reverting stochastic vol => volatility clustering
        let drift = 0;        // slow, wandering trend
        let forming: Candle = {open: price, high: price, low: price, close: price};

        // Smoothed vertical scale so the frame doesn't snap when a jump lands.
        let lowShown = 90;
        let highShown = 110;
        let framed = false;

        // One Brownian increment with clustering vol + occasional jump — the "complex noise".
        function tick(): void {
            volatility += (1.0 - volatility) * 0.02 + standardNormal() * 0.06;
            volatility = Math.max(0.35, Math.min(3.4, volatility));

            drift += standardNormal() * 0.004;
            drift = Math.max(-0.12, Math.min(0.12, drift));

            let jump = 0;
            if (Math.random() < 0.015) jump = standardNormal() * volatility * 6;

            price += drift + standardNormal() * volatility + jump;
            if (price < 5) price = 5;

            forming.close = price;
            if (price > forming.high) forming.high = price;
            if (price < forming.low) forming.low = price;
        }

        function sealCandle(): void {
            candles.push(forming);
            if (candles.length > MAX_CANDLES) candles.shift();
            forming = {open: price, high: price, low: price, close: price};
        }

        // Warm-start with a full tape of history.
        for (let i = 0; i < MAX_CANDLES; i++) {
            for (let t = 0; t < 6; t++) tick();
            sealCandle();
        }

        // --- sizing (device-pixel aware) ---
        let width = 0;
        let height = 0;
        function resize(): void {
            const dpr = Math.min(window.devicePixelRatio || 1, 2);
            width = view.clientWidth;
            height = view.clientHeight;
            view.width = Math.max(1, Math.round(width * dpr));
            view.height = Math.max(1, Math.round(height * dpr));
            ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        }
        resize();
        // Resizing a canvas wipes it, and ResizeObserver always fires once on observe — so repaint here
        // too, or the tape stays blank whenever rAF isn't running (reduced motion, a throttled tab).
        const observer = new ResizeObserver(() => {
            resize();
            draw();
        });
        observer.observe(view);

        function draw(): void {
            const visible = candles.concat(forming);

            let low = Infinity;
            let high = -Infinity;
            for (const candle of visible) {
                if (candle.low < low) low = candle.low;
                if (candle.high > high) high = candle.high;
            }
            const pad = (high - low) * 0.12 || 1;
            low -= pad;
            high += pad;
            // Ease the scale while animating; snap it on the first paint so a still frame is framed right.
            const ease = framed ? 0.08 : 1;
            framed = true;
            lowShown += (low - lowShown) * ease;
            highShown += (high - highShown) * ease;

            const span = Math.max(highShown - lowShown, 1e-6);
            const yOf = (p: number) => height - ((p - lowShown) / span) * height;

            ctx.clearRect(0, 0, width, height);

            const slot = width / (MAX_CANDLES + 1);
            const bodyWidth = Math.max(2, slot * 0.62);
            const startX = width - visible.length * slot; // right-align: newest hugs the edge

            for (let i = 0; i < visible.length; i++) {
                const candle = visible[i];
                const centerX = startX + i * slot + slot / 2;
                const rising = candle.close >= candle.open;

                ctx.strokeStyle = rising ? UP_WICK : DOWN_WICK;
                ctx.lineWidth = Math.max(1, bodyWidth * 0.12);
                ctx.beginPath();
                ctx.moveTo(centerX, yOf(candle.high));
                ctx.lineTo(centerX, yOf(candle.low));
                ctx.stroke();

                ctx.fillStyle = rising ? UP_BODY : DOWN_BODY;
                const yOpen = yOf(candle.open);
                const yClose = yOf(candle.close);
                const top = Math.min(yOpen, yClose);
                const bodyHeight = Math.max(1.5, Math.abs(yClose - yOpen));
                ctx.fillRect(centerX - bodyWidth / 2, top, bodyWidth, bodyHeight);
            }
        }

        let raf = 0;
        let accumulator = 0;
        let last = performance.now();

        function frame(now: number): void {
            const delta = Math.min(now - last, 60);
            last = now;
            accumulator += delta;

            tick();
            tick();
            while (accumulator >= CANDLE_MS) {
                sealCandle();
                accumulator -= CANDLE_MS;
            }
            draw();
            raf = requestAnimationFrame(frame);
        }

        draw(); // eager first paint — rAF is throttled while the tab is hidden
        if (!reduceMotion) {
            raf = requestAnimationFrame(frame);
        }

        return () => {
            cancelAnimationFrame(raf);
            observer.disconnect();
        };
    }, []);

    return <canvas ref={canvasRef} className={className} aria-hidden="true"/>;
}
