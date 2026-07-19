import {useCallback, useMemo, useRef, type ReactNode} from "react";
import {buildChartScale} from "@/lib/market/ChartScale.ts";
import {
    clamp, formatPct, pctFromReference, PROTECTION_PRICE_STEP, roundPrice,
} from "@/lib/market/ProtectionPricing.ts";

interface ChartProtectionOverlayProps {
    height: number;
    scalePrices: number[];
    referencePrice: number;
    stopPrice: number;
    takePrice: number;
    stopMin: number;
    stopMax: number;
    takeMin: number;
    takeMax: number;
    onStopChange: (price: number) => void;
    onTakeChange: (price: number) => void;
    armedStopPrice?: number | null;
    armedTakePrice?: number | null;
    children: ReactNode;
}

// Draggable stop / take-profit lines over the modal chart — synced with the ticket sliders.
export function ChartProtectionOverlay({
    height, scalePrices, referencePrice, stopPrice, takePrice,
    stopMin, stopMax, takeMin, takeMax, onStopChange, onTakeChange,
    armedStopPrice, armedTakePrice, children,
}: ChartProtectionOverlayProps) {
    const overlayRef = useRef<HTMLDivElement>(null);
    const dragRef = useRef<{ kind: "stop" | "take"; pointerId: number } | null>(null);

    const allPrices = useMemo(() => {
        const extras = [referencePrice, stopPrice, takePrice, armedStopPrice, armedTakePrice]
            .filter((price): price is number => price != null && price > 0);
        return [...scalePrices, ...extras];
    }, [scalePrices, referencePrice, stopPrice, takePrice, armedStopPrice, armedTakePrice]);

    const scale = useMemo(() => buildChartScale(allPrices, height), [allPrices, height]);

    const snapPrice = useCallback((raw: number, min: number, max: number) => {
        const stepped = roundPrice(Math.round(raw / PROTECTION_PRICE_STEP) * PROTECTION_PRICE_STEP);
        return clamp(stepped, min, max);
    }, []);

    const handlePointerMove = useCallback((event: React.PointerEvent) => {
        const drag = dragRef.current;
        const overlay = overlayRef.current;
        if (!drag || !overlay || !scale || event.pointerId !== drag.pointerId) return;

        const rect = overlay.getBoundingClientRect();
        const y = event.clientY - rect.top;
        const price = snapPrice(
            scale.yToPrice(y),
            drag.kind === "stop" ? stopMin : takeMin,
            drag.kind === "stop" ? stopMax : takeMax,
        );

        if (drag.kind === "stop") onStopChange(price);
        else onTakeChange(price);
    }, [scale, snapPrice, stopMin, stopMax, takeMin, takeMax, onStopChange, onTakeChange]);

    const endDrag = useCallback((event: React.PointerEvent) => {
        if (dragRef.current?.pointerId !== event.pointerId) return;
        dragRef.current = null;
        overlayRef.current?.releasePointerCapture(event.pointerId);
    }, []);

    const startDrag = useCallback((kind: "stop" | "take", event: React.PointerEvent) => {
        event.preventDefault();
        event.stopPropagation();
        dragRef.current = {kind, pointerId: event.pointerId};
        overlayRef.current?.setPointerCapture(event.pointerId);
    }, []);

    if (!scale) return <>{children}</>;

    return (
        <div ref={overlayRef} className="ml-chart-overlay"
             style={{height}}
             onPointerMove={handlePointerMove}
             onPointerUp={endDrag}
             onPointerCancel={endDrag}>
            {children}
            <div className="ml-chart-overlay-lines" aria-hidden="true">
                <ReferenceLine scale={scale} price={referencePrice}/>
                {armedStopPrice != null && armedStopPrice > 0 && (
                    <PriceLine scale={scale} price={armedStopPrice} kind="armed-stop"
                               label={`STP ${armedStopPrice.toFixed(2)}`}/>
                )}
                {armedTakePrice != null && armedTakePrice > 0 && (
                    <PriceLine scale={scale} price={armedTakePrice} kind="armed-take"
                               label={`TGT ${armedTakePrice.toFixed(2)}`}/>
                )}
                <DraggableLine scale={scale} price={stopPrice} reference={referencePrice}
                               kind="stop" label="Stop"
                               onPointerDown={(event) => startDrag("stop", event)}/>
                <DraggableLine scale={scale} price={takePrice} reference={referencePrice}
                               kind="take" label="Target"
                               onPointerDown={(event) => startDrag("take", event)}/>
            </div>
        </div>
    );
}

function ReferenceLine({scale, price}: { scale: NonNullable<ReturnType<typeof buildChartScale>>; price: number }) {
    return (
        <div className="ml-chart-price-line reference" style={{top: scale.priceToY(price)}}>
            <span className="ml-chart-line-tag">avg {price.toFixed(2)}</span>
        </div>
    );
}

function PriceLine({scale, price, kind, label}: {
    scale: NonNullable<ReturnType<typeof buildChartScale>>;
    price: number;
    kind: "armed-stop" | "armed-take";
    label: string;
}) {
    return (
        <div className={`ml-chart-price-line ${kind}`} style={{top: scale.priceToY(price)}}>
            <span className="ml-chart-line-tag">{label}</span>
        </div>
    );
}

function DraggableLine({scale, price, reference, kind, label, onPointerDown}: {
    scale: NonNullable<ReturnType<typeof buildChartScale>>;
    price: number;
    reference: number;
    kind: "stop" | "take";
    label: string;
    onPointerDown: (event: React.PointerEvent) => void;
}) {
    const pct = formatPct(pctFromReference(price, reference));

    return (
        <div className={`ml-chart-price-line draggable ${kind}`}
             style={{top: scale.priceToY(price)}}
             onPointerDown={onPointerDown}>
            <span className="ml-chart-line-handle">
                {label} {price.toFixed(2)} · {pct}
            </span>
        </div>
    );
}
