import {useState} from "react";
import {PillGroup} from "@/components/ui/PillGroup.tsx";
import {OrderRow} from "@/components/trading/OrderRow.tsx";
import {extractHubError} from "@/lib/api/hubErrors.ts";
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
    // The run's trade budget (null while spectating): the ticket shows n / max and locks at the cap.
    tradesUsed: number | null;
    maxTradesPerRun: number | null;
    // This symbol's orders, newest first, each at its latest lifecycle state.
    orders: PlayerOrderView[];
    placeOrder: (request: PlaceOrderRequest) => Promise<string>;
    cancelOrder: (orderId: string) => Promise<void>;
}

export function TradeTicketPanel({symbol, bestBid, bestAsk, canTrade, tradesUsed, maxTradesPerRun, orders, placeOrder, cancelOrder}: TradeTicketPanelProps) {
    const [quantity, setQuantity] = useState(100);
    const [orderType, setOrderType] = useState<PlayerOrderType>("Market");
    const [limitPrice, setLimitPrice] = useState<string>("");
    const [triggerPrice, setTriggerPrice] = useState<string>("");
    const [error, setError] = useState<string | null>(null);

    const isTriggerType = orderType === "StopLoss" || orderType === "TakeProfit";
    // AGB-16: the game-type's completed-trade cap — BUYS ONLY (sells are exits and always go
    // through); the server rejects capped buys too.
    const atTradeCap = tradesUsed !== null && maxTradesPerRun !== null && tradesUsed >= maxTradesPerRun;
    const canBuy = canTrade && !atTradeCap;
    const buyDisabledTitle = !canTrade ? "Sign in to trade" : atTradeCap ? "Buy limit reached for this run — sells are still allowed" : undefined;
    const sellDisabledTitle = canTrade ? undefined : "Sign in to trade";
    const workingOrders = orders.filter(order => order.status === "Working");
    const finishedOrders = orders.filter(order => order.status !== "Working").slice(0, RECENT_ORDER_COUNT);

    async function handlePlace(side: "Buy" | "Sell") {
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
            setError(extractHubError(placeFailure));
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
                       onChange={(event) => setQuantity(Math.max(1, Number(event.currentTarget.value)))}/>

                {orderType === "Limit" && (
                    <>
                        <label className="ml-hint" htmlFor="ticket-limit">limit</label>
                        <input id="ticket-limit" className="ml-input-dashed ml-ticket-qty" type="number"
                               min={0.01} step={0.01} placeholder={bestAsk?.toFixed(2) ?? ""}
                               value={limitPrice} onChange={(event) => setLimitPrice(event.currentTarget.value)}/>
                    </>
                )}
                {isTriggerType && (
                    <>
                        <label className="ml-hint" htmlFor="ticket-trigger">
                            {orderType === "StopLoss" ? "stop" : "target"}
                        </label>
                        <input id="ticket-trigger" className="ml-input-dashed ml-ticket-qty" type="number"
                               min={0.01} step={0.01} placeholder={bestBid?.toFixed(2) ?? ""}
                               value={triggerPrice} onChange={(event) => setTriggerPrice(event.currentTarget.value)}/>
                    </>
                )}
            </div>

            <div className="d-flex gap-2 mt-2">
                {isTriggerType
                    // Stop types protect an existing position — they only ever sell, so the
                    // buy cap never gates them.
                    ? <button className="ml-ticket-btn sell" disabled={!canTrade || !(Number(triggerPrice) > 0)}
                              onClick={() => handlePlace("Sell")}
                              title={sellDisabledTitle}>
                        Arm {orderType === "StopLoss" ? "stop-loss" : "take-profit"}
                    </button>
                    : <>
                        <button className="ml-ticket-btn buy"
                                disabled={!canBuy || (orderType === "Limit" && !(Number(limitPrice) > 0))}
                                onClick={() => handlePlace("Buy")}
                                title={buyDisabledTitle}>
                            Buy {orderType === "Market" && bestAsk !== undefined ? `@ ${bestAsk.toFixed(2)}` : ""}
                        </button>
                        <button className="ml-ticket-btn sell"
                                disabled={!canTrade || (orderType === "Limit" && !(Number(limitPrice) > 0))}
                                onClick={() => handlePlace("Sell")}
                                title={sellDisabledTitle}>
                            Sell {orderType === "Market" && bestBid !== undefined ? `@ ${bestBid.toFixed(2)}` : ""}
                        </button>
                    </>}
            </div>

            {canTrade && tradesUsed !== null && maxTradesPerRun !== null && (
                <div className={atTradeCap ? "ml-ticket-error mt-2" : "ml-hint mt-2"}>
                    buys {tradesUsed.toLocaleString()} / {maxTradesPerRun.toLocaleString()}{atTradeCap ? " — limit reached, sells still allowed" : ""}
                </div>
            )}
            {error && <div className="ml-ticket-error mt-2">{error}</div>}
            {!canTrade && <div className="ml-hint mt-2">spectating — sign in to trade</div>}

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
