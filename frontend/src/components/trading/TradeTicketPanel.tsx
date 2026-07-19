import {useCallback, useEffect, useMemo, useState} from "react";
import {PillGroup} from "@/components/ui/PillGroup.tsx";
import {OrderRow} from "@/components/trading/OrderRow.tsx";
import {extractHubError} from "@/lib/api/hubErrors.ts";
import {maxBuyQuantity, TICKET_QTY_MIN} from "@/lib/market/TicketSizing.ts";
import {
    clamp, defaultStopPrice, defaultTakePrice, deriveMark, formatPct, limitBounds,
    PROTECTION_PRICE_STEP, protectionReference, pctFromReference, stopBounds, takeBounds,
} from "@/lib/market/ProtectionPricing.ts";
import type {PlaceOrderRequest, PlayerOrderType, PlayerOrderView} from "@/types/Sessions/Orders.ts";

const ORDER_TYPE_OPTIONS: { value: PlayerOrderType; label: string }[] = [
    {value: "Market", label: "Market"},
    {value: "Limit", label: "Limit"},
];

const RECENT_ORDER_COUNT = 4;

interface TradeTicketPanelProps {
    symbol: string;
    bestBid: number | undefined;
    bestAsk: number | undefined;
    markPrice?: number;
    positionQuantity?: number;
    positionAverageCost?: number;
    availableCash?: number;
    stopPrice?: number;
    takePrice?: number;
    onStopChange?: (price: number) => void;
    onTakeChange?: (price: number) => void;
    canTrade: boolean;
    tradesUsed: number | null;
    maxTradesPerRun: number | null;
    orders: PlayerOrderView[];
    placeOrder: (request: PlaceOrderRequest) => Promise<string>;
    cancelOrder: (orderId: string) => Promise<void>;
}

export function TradeTicketPanel({
    symbol, bestBid, bestAsk, markPrice, positionQuantity = 0, positionAverageCost,
    availableCash = 0, stopPrice: stopPriceProp, takePrice: takePriceProp,
    onStopChange, onTakeChange, canTrade, tradesUsed, maxTradesPerRun, orders, placeOrder, cancelOrder,
}: TradeTicketPanelProps) {
    const mark = deriveMark(bestBid, bestAsk, markPrice);
    const reference = protectionReference(mark, positionQuantity, positionAverageCost);

    const [quantity, setQuantity] = useState(50);
    const [orderType, setOrderType] = useState<PlayerOrderType>("Market");
    const [limitPrice, setLimitPrice] = useState(mark);
    const [internalStop, setInternalStop] = useState(defaultStopPrice(mark));
    const [internalTake, setInternalTake] = useState(defaultTakePrice(mark));
    const [error, setError] = useState<string | null>(null);

    const stopPrice = stopPriceProp ?? internalStop;
    const takePrice = takePriceProp ?? internalTake;
    const setStopPrice = onStopChange ?? setInternalStop;
    const setTakePrice = onTakeChange ?? setInternalTake;

    useEffect(() => {
        setLimitPrice(mark);
        setInternalStop(defaultStopPrice(mark));
        setInternalTake(defaultTakePrice(mark));
    }, [symbol]); // reset ticket defaults when switching instruments — not on every tick

    const limits = useMemo(() => limitBounds(mark), [mark]);
    const stops = useMemo(() => stopBounds(mark), [mark]);
    const takes = useMemo(() => takeBounds(mark), [mark]);

    const atTradeCap = tradesUsed !== null && maxTradesPerRun !== null && tradesUsed >= maxTradesPerRun;
    const canBuy = canTrade && !atTradeCap;
    const buyDisabledTitle = !canTrade ? "Sign in to trade" : atTradeCap ? "Buy limit reached for this run — sells are still allowed" : undefined;
    const sellDisabledTitle = canTrade ? undefined : "Sign in to trade";
    const workingOrders = orders.filter(order => order.status === "Working");
    const finishedOrders = orders.filter(order => order.status !== "Working").slice(0, RECENT_ORDER_COUNT);
    const hasPosition = positionQuantity > 0;

    const clampedLimit = clamp(limitPrice, limits.min, limits.max);
    const clampedStop = clamp(stopPrice, stops.min, stops.max);
    const clampedTake = clamp(takePrice, takes.min, takes.max);
    const buyPrice = orderType === "Limit" ? clampedLimit : (bestAsk ?? mark);
    const maxQty = Math.max(TICKET_QTY_MIN, maxBuyQuantity(availableCash, buyPrice));
    const clampedQuantity = clamp(quantity, TICKET_QTY_MIN, maxQty);
    const canAffordBuy = maxBuyQuantity(availableCash, buyPrice) >= clampedQuantity;

    useEffect(() => {
        setQuantity(current => clamp(current, TICKET_QTY_MIN, maxQty));
    }, [maxQty]);

    const submitOrder = useCallback((request: PlaceOrderRequest) => {
        setError(null);
        placeOrder(request).catch(placeFailure => setError(extractHubError(placeFailure)));
    }, [placeOrder]);

    const handlePlace = useCallback((side: "Buy" | "Sell") => {
        submitOrder({
            symbol,
            side,
            type: orderType,
            quantity: clampedQuantity,
            limitPrice: orderType === "Limit" ? clampedLimit : null,
            triggerPrice: null,
        });
    }, [submitOrder, symbol, orderType, clampedQuantity, clampedLimit]);

    const handleArmStop = useCallback(() => {
        submitOrder({
            symbol,
            side: "Sell",
            type: "StopLoss",
            quantity: clampedQuantity,
            triggerPrice: clampedStop,
        });
    }, [submitOrder, symbol, clampedQuantity, clampedStop]);

    const handleArmTake = useCallback(() => {
        submitOrder({
            symbol,
            side: "Sell",
            type: "TakeProfit",
            quantity: clampedQuantity,
            triggerPrice: clampedTake,
        });
    }, [submitOrder, symbol, clampedQuantity, clampedTake]);

    return (
        <div className="ml-ticket">
            <h6 className="ml-section-title">Trade</h6>

            <PillGroup options={ORDER_TYPE_OPTIONS} value={orderType}
                       onChange={(value) => { setOrderType(value); setError(null); }}
                       ariaLabel="Order type"/>

            <TicketSlider id="ticket-quantity" label="qty"
                          min={TICKET_QTY_MIN} max={maxQty} step={1} value={clampedQuantity}
                          formatValue={value => value.toLocaleString()}
                          onChange={setQuantity}/>

            {orderType === "Limit" && (
                <TicketSlider id="ticket-limit" label="limit"
                              min={limits.min} max={limits.max} step={PROTECTION_PRICE_STEP}
                              value={clampedLimit} formatValue={value => value.toFixed(2)}
                              onChange={setLimitPrice}/>
            )}

            <div className="d-flex gap-2 mt-2">
                <button className="ml-ticket-btn buy" disabled={!canBuy || !canAffordBuy}
                        onClick={() => handlePlace("Buy")}
                        title={!canAffordBuy ? "Not enough cash for this size" : buyDisabledTitle}>
                    Buy {orderType === "Market" && bestAsk !== undefined ? `@ ${bestAsk.toFixed(2)}` : ""}
                </button>
                <button className="ml-ticket-btn sell" disabled={!canTrade}
                        onClick={() => handlePlace("Sell")}
                        title={sellDisabledTitle}>
                    Sell {orderType === "Market" && bestBid !== undefined ? `@ ${bestBid.toFixed(2)}` : ""}
                </button>
            </div>

            {canTrade && tradesUsed !== null && maxTradesPerRun !== null && (
                <div className={atTradeCap ? "ml-ticket-error mt-2" : "ml-hint mt-2"}>
                    buys {tradesUsed.toLocaleString()} / {maxTradesPerRun.toLocaleString()}{atTradeCap ? " — limit reached, sells still allowed" : ""}
                </div>
            )}
            {error && <div className="ml-ticket-error mt-2">{error}</div>}
            {!canTrade && <div className="ml-hint mt-2">spectating — sign in to trade</div>}

            <div className="ml-ticket-protections mt-2">
                <div className="ml-ticket-protections-title">Protections</div>
                <div className="ml-hint mb-2">
                    drag lines on chart · % vs {hasPosition ? "avg" : "mark"} {reference.toFixed(2)}
                </div>
                {!hasPosition && canTrade && (
                    <div className="ml-hint mb-2">open a position to arm stop / target</div>
                )}
                <ProtectionSlider id="ticket-stop" label="stop-loss" kind="stop"
                                  min={stops.min} max={stops.max} step={PROTECTION_PRICE_STEP}
                                  value={clampedStop} reference={reference}
                                  onChange={setStopPrice}/>
                <button className="ml-ticket-protect-btn stop mt-1"
                        disabled={!canTrade || !hasPosition}
                        onClick={handleArmStop}
                        title={!hasPosition ? "No position to protect" : sellDisabledTitle}>
                    {formatProtectionAction("stop", clampedStop, reference)}
                </button>

                <ProtectionSlider id="ticket-take" label="take-profit" kind="take" className="mt-2"
                                  min={takes.min} max={takes.max} step={PROTECTION_PRICE_STEP}
                                  value={clampedTake} reference={reference}
                                  onChange={setTakePrice}/>
                <button className="ml-ticket-protect-btn take mt-1"
                        disabled={!canTrade || !hasPosition}
                        onClick={handleArmTake}
                        title={!hasPosition ? "No position to protect" : sellDisabledTitle}>
                    {formatProtectionAction("target", clampedTake, reference)}
                </button>
            </div>

            {workingOrders.length > 0 && (
                <div className="mt-2">
                    <h6 className="ml-section-title">Working</h6>
                    {workingOrders.map(order => (
                        <OrderRow key={order.orderID} order={order} variant="ticket"
                                  onCancel={() => cancelOrder(order.orderID).catch(cancelFailure => setError(extractHubError(cancelFailure)))}/>
                    ))}
                </div>
            )}

            {finishedOrders.length > 0 && (
                <div className="mt-2">
                    <h6 className="ml-section-title">Recent</h6>
                    {finishedOrders.map(order => <OrderRow key={order.orderID} order={order} variant="ticket"/>)}
                </div>
            )}
        </div>
    );
}

function formatProtectionAction(kind: "stop" | "target", price: number, reference: number): string {
    const pct = formatPct(pctFromReference(price, reference));
    return `Arm ${kind} · ${price.toFixed(2)} · ${pct}`;
}

function ProtectionSlider({id, label, kind, min, max, step, value, reference, onChange, className}: {
    id: string;
    label: string;
    kind: "stop" | "take";
    min: number;
    max: number;
    step: number;
    value: number;
    reference: number;
    onChange: (value: number) => void;
    className?: string;
}) {
    const pct = pctFromReference(value, reference);

    return (
        <div className={`ml-ticket-slider ${className ?? ""}`.trim()}>
            <div className="d-flex justify-content-between align-items-baseline gap-2">
                <label className="ml-hint mb-0" htmlFor={id}>{label}</label>
                <span className="ml-ticket-protection-value">
                    <span className="price">{value.toFixed(2)}</span>
                    <span className={`pct ${kind === "stop" ? "down" : "up"}`}>{formatPct(pct)}</span>
                </span>
            </div>
            <input id={id} type="range" className="ml-ticket-range"
                   min={min} max={max} step={step} value={value}
                   onChange={(event) => onChange(Number(event.currentTarget.value))}/>
        </div>
    );
}

function TicketSlider({id, label, min, max, step, value, formatValue, onChange, className}: {
    id: string;
    label: string;
    min: number;
    max: number;
    step: number;
    value: number;
    formatValue: (value: number) => string;
    onChange: (value: number) => void;
    className?: string;
}) {
    return (
        <div className={`ml-ticket-slider ${className ?? ""}`.trim()}>
            <div className="d-flex justify-content-between align-items-baseline gap-2">
                <label className="ml-hint mb-0" htmlFor={id}>{label}</label>
                <span className="ml-ticket-slider-value">{formatValue(value)}</span>
            </div>
            <input id={id} type="range" className="ml-ticket-range"
                   min={min} max={max} step={step} value={value}
                   onChange={(event) => onChange(Number(event.currentTarget.value))}/>
        </div>
    );
}
