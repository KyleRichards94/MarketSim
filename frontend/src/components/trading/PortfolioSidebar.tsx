import {Sparkline} from "@/components/charts/Sparkline.tsx";
import type {PortfolioView} from "@/types/Sessions/Portfolio.ts";
import type {PlayerOrderView} from "@/types/Sessions/Orders.ts";

// The session account, pinned to the right of the trading grid: equity marked against the
// frame on screen, its recent movement, the cash/P&L breakdown, every open position, and the
// orders still working in the books (resting limits, armed stop/take-profit triggers).
// Only rendered for authenticated joiners — spectators have no account.
export function PortfolioSidebar({portfolio, equitySeries, orders, cancelOrder}: {
    portfolio: PortfolioView;
    equitySeries: number[];
    orders: PlayerOrderView[];
    cancelOrder: (orderId: string) => Promise<void>;
}) {
    const workingOrders = orders.filter(order => order.status === "Working");
    const sessionPnL = portfolio.equity - portfolio.startingCash;
    const sessionPnLPct = portfolio.startingCash > 0 ? (sessionPnL / portfolio.startingCash) * 100 : 0;
    const isUp = sessionPnL >= 0;

    return (
        <aside className="ml-portfolio-sidebar">
            <div className="ml-card">
                <div className="d-flex justify-content-between align-items-baseline">
                    <h6 className="ml-section-title mb-0 border-0">Portfolio</h6>
                    <span className={`ml-change ${isUp ? "up" : "down"}`}>
                        {isUp ? "▲" : "▼"} {Math.abs(sessionPnLPct).toFixed(2)}%
                    </span>
                </div>

                <div className="ml-price mt-1">{Money(portfolio.equity)}</div>
                <div className="ml-hint">equity · tick {portfolio.tickIndex.toLocaleString()}</div>

                <div className="my-2">
                    <Sparkline values={equitySeries} height={42}/>
                </div>

                <div className="ml-portfolio-stat"><span>Cash</span><span>{Money(portfolio.cash)}</span></div>
                <div className="ml-portfolio-stat">
                    <span>Unrealized P&L</span>
                    <SignedMoney value={portfolio.unrealizedPnL}/>
                </div>
                <div className="ml-portfolio-stat">
                    <span>Realized P&L</span>
                    <SignedMoney value={portfolio.realizedPnL}/>
                </div>
                <div className="ml-portfolio-stat">
                    <span>Session P&L</span>
                    <SignedMoney value={sessionPnL}/>
                </div>
            </div>

            {workingOrders.length > 0 && (
                <div className="ml-card mt-3">
                    <h6 className="ml-section-title">Working orders</h6>
                    {workingOrders.map(order => (
                        <div className="ml-order-row" key={order.orderID} title={order.type}>
                            <span className={`side ${order.side === "Buy" ? "up" : "down"}`}>
                                {order.side === "Buy" ? "B" : "S"}
                            </span>
                            <span className="detail">
                                {order.symbol} {order.filledQuantity}/{order.quantity}
                                {order.limitPrice !== null && ` lim ${order.limitPrice.toFixed(2)}`}
                                {order.triggerPrice !== null && ` trg ${order.triggerPrice.toFixed(2)}`}
                            </span>
                            <button className="ml-order-cancel" aria-label={`Cancel ${order.symbol} order`}
                                    title="Cancel order"
                                    onClick={() => cancelOrder(order.orderID).catch(console.error)}>
                                ×
                            </button>
                        </div>
                    ))}
                </div>
            )}

            <div className="ml-card mt-3">
                <h6 className="ml-section-title">Positions</h6>
                {portfolio.positions.length === 0
                    ? <p className="ml-hint mb-0 mt-2">No open positions — open any instrument to trade.</p>
                    : portfolio.positions.map(position => (
                        <div className="ml-portfolio-position" key={position.symbol}>
                            <div className="d-flex justify-content-between">
                                <span className="ml-symbol">{position.symbol}</span>
                                <SignedMoney value={position.unrealizedPnL}/>
                            </div>
                            <div className="ml-quote-row">
                                <span>{position.quantity.toLocaleString()} @ {position.averageCost.toFixed(2)}</span>
                                <span>mark {position.markPrice.toFixed(2)}</span>
                            </div>
                        </div>
                    ))}
            </div>
        </aside>
    );
}

function Money(value: number): string {
    return value.toLocaleString(undefined, {minimumFractionDigits: 2, maximumFractionDigits: 2});
}

function SignedMoney({value}: { value: number }) {
    const isUp = value >= 0;
    return (
        <span className={`ml-change ${isUp ? "up" : "down"}`}>
            {isUp ? "+" : "−"}{Money(Math.abs(value))}
        </span>
    );
}
