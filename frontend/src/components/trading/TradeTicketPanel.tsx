import {useState} from "react";
import {PillGroup} from "@/components/ui/PillGroup.tsx";
import type {PlaceOrderRequest, PlayerOrderType, PlayerOrderView} from "@/types/Sessions/Orders.ts";

// The live order ticket. Orders go into the SAME book the bots trade — market orders take
// whatever the book offers this tick, limits rest as real depth until hit or cancelled, and
// stop-loss / take-profit arm a server-side trigger that sells through the same path. The
// lifecycle streams back on "OrderUpdate" and renders below the buttons.
const ORDER_TYPE_OPTIONS: { value: PlayerOrderType; label: string }[] = [
    {value: "Market", label: "Market"},
    {value: "Limit", label: "Limit"},
    {value: "StopLoss", label: "Stop-loss"},
    {value: "TakeProfit", label: "Take-profit"},
];

// How many finished orders stay visible under the ticket before scrolling out of mind.
const RECENT_ORDER_COUNT = 4;

interface TradeTicketPanelProps {
    symbol: string;
    bestBid: number | undefined;
    bestAsk: number | undefined;
    // False for spectators (no account) — the ticket renders but stays disabled.
    canTrade: boolean;
    // This symbol's orders, newest first, each at its latest lifecycle state.
    orders: PlayerOrderView[];
    placeOrder: (request: PlaceOrderRequest) => Promise<string>;
    cancelOrder: (orderId: string) => Promise<void>;
}

export function TradeTicketPanel({symbol, bestBid, bestAsk, canTrade, orders, placeOrder, cancelOrder}: TradeTicketPanelProps) {
    const [quantity, setQuantity] = useState(100);
    const [orderType, setOrderType] = useState<PlayerOrderType>("Market");
    const [limitPrice, setLimitPrice] = useState<string>("");
    const [triggerPrice, setTriggerPrice] = useState<string>("");
    const [error, setError] = useState<string | null>(null);

    const isTriggerType = orderType === "StopLoss" || orderType === "TakeProfit";
    const workingOrders = orders.filter(order => order.status === "Working");
    const finishedOrders = orders.filter(order => order.status !== "Working").slice(0, RECENT_ORDER_COUNT);

    async function HandlePlace(side: "Buy" | "Sell") {
        setError(null);
        try {
            await placeOrder({
                symbol,
                side,
                type: orderType,
                quantity,
                limitPrice: orderType === "Limit" ? Number(limitPrice) : null,
                triggerPrice: isTriggerType ? Number(triggerPrice) : null,
            });
        } catch (placeFailure) {
            setError(ExtractHubError(placeFailure));
        }
    }

    return (
        <div className="ml-ticket">
            <h6 className="ml-section-title">Trade</h6>

            <PillGroup options={ORDER_TYPE_OPTIONS} value={orderType}
                       onChange={(value) => { setOrderType(value); setError(null); }}
                       ariaLabel="Order type"/>

            <div className="d-flex align-items-center gap-2 mt-2 flex-wrap">
                <label className="ml-hint" htmlFor="ticket-quantity">qty</label>
                <input id="ticket-quantity" className="ml-input-dashed ml-ticket-qty" type="number"
                       min={1} value={quantity}
                       onChange={(e) => setQuantity(Math.max(1, Number(e.currentTarget.value)))}/>

                {orderType === "Limit" && (
                    <>
                        <label className="ml-hint" htmlFor="ticket-limit">limit</label>
                        <input id="ticket-limit" className="ml-input-dashed ml-ticket-qty" type="number"
                               min={0.01} step={0.01} placeholder={bestAsk?.toFixed(2) ?? ""}
                               value={limitPrice} onChange={(e) => setLimitPrice(e.currentTarget.value)}/>
                    </>
                )}
                {isTriggerType && (
                    <>
                        <label className="ml-hint" htmlFor="ticket-trigger">
                            {orderType === "StopLoss" ? "stop" : "target"}
                        </label>
                        <input id="ticket-trigger" className="ml-input-dashed ml-ticket-qty" type="number"
                               min={0.01} step={0.01} placeholder={bestBid?.toFixed(2) ?? ""}
                               value={triggerPrice} onChange={(e) => setTriggerPrice(e.currentTarget.value)}/>
                    </>
                )}
            </div>

            <div className="d-flex gap-2 mt-2">
                {isTriggerType
                    // Stop types protect an existing position — they only ever sell.
                    ? <button className="ml-ticket-btn sell" disabled={!canTrade || !(Number(triggerPrice) > 0)}
                              onClick={() => HandlePlace("Sell")}
                              title={canTrade ? undefined : "Sign in to trade"}>
                        Arm {orderType === "StopLoss" ? "stop-loss" : "take-profit"}
                    </button>
                    : <>
                        <button className="ml-ticket-btn buy"
                                disabled={!canTrade || (orderType === "Limit" && !(Number(limitPrice) > 0))}
                                onClick={() => HandlePlace("Buy")}
                                title={canTrade ? undefined : "Sign in to trade"}>
                            Buy {orderType === "Market" && bestAsk !== undefined ? `@ ${bestAsk.toFixed(2)}` : ""}
                        </button>
                        <button className="ml-ticket-btn sell"
                                disabled={!canTrade || (orderType === "Limit" && !(Number(limitPrice) > 0))}
                                onClick={() => HandlePlace("Sell")}
                                title={canTrade ? undefined : "Sign in to trade"}>
                            Sell {orderType === "Market" && bestBid !== undefined ? `@ ${bestBid.toFixed(2)}` : ""}
                        </button>
                    </>}
            </div>

            {error && <div className="ml-ticket-error mt-2">{error}</div>}
            {!canTrade && <div className="ml-hint mt-2">spectating — sign in to trade</div>}

            {workingOrders.length > 0 && (
                <div className="mt-2">
                    <h6 className="ml-section-title">Working</h6>
                    {workingOrders.map(order => (
                        <OrderRow key={order.orderID} order={order}
                                  onCancel={() => cancelOrder(order.orderID).catch(cancelFailure => setError(ExtractHubError(cancelFailure)))}/>
                    ))}
                </div>
            )}

            {finishedOrders.length > 0 && (
                <div className="mt-2">
                    <h6 className="ml-section-title">Recent</h6>
                    {finishedOrders.map(order => <OrderRow key={order.orderID} order={order}/>)}
                </div>
            )}
        </div>
    );
}

// One order at its latest state: what was asked, what actually filled, and why it ended the
// way it did. Working orders carry the cancel control.
function OrderRow({order, onCancel}: { order: PlayerOrderView; onCancel?: () => void }) {
    const priceLabel = order.averageFillPrice !== null
        ? `@ ${order.averageFillPrice.toFixed(2)}`
        : order.limitPrice !== null
            ? `lim ${order.limitPrice.toFixed(2)}`
            : order.triggerPrice !== null
                ? `trg ${order.triggerPrice.toFixed(2)}`
                : "";

    return (
        <div className="ml-order-row" title={order.reason ?? undefined}>
            <span className={`side ${order.side === "Buy" ? "up" : "down"}`}>{order.side === "Buy" ? "B" : "S"}</span>
            <span className="detail">
                {order.filledQuantity}/{order.quantity} {priceLabel}
            </span>
            <span className={`status status-${order.status.toLowerCase()}`}>{StatusLabel(order.status)}</span>
            {onCancel && (
                <button className="ml-order-cancel" aria-label="Cancel order" title="Cancel order" onClick={onCancel}>
                    ×
                </button>
            )}
        </div>
    );
}

function StatusLabel(status: PlayerOrderView["status"]): string {
    switch (status) {
        case "PartiallyFilled": return "partial";
        case "Working": return "working";
        default: return status.toLowerCase();
    }
}

// SignalR surfaces HubException text as "An unexpected error occurred... HubException: <msg>".
// Show just the message part.
function ExtractHubError(failure: unknown): string {
    const raw = failure instanceof Error ? failure.message : String(failure);
    const marker = "HubException: ";
    const markerIndex = raw.indexOf(marker);
    return markerIndex >= 0 ? raw.slice(markerIndex + marker.length) : raw;
}
