import type {PlayerOrderType, PlayerOrderView} from "@/types/Sessions/Orders.ts";

const TYPE_LABEL: Record<PlayerOrderType, string> = {
    Market: "MKT",
    Limit: "LIM",
    StopLoss: "STP",
    TakeProfit: "TGT",
};

function badgeTitle(order: PlayerOrderView): string {
    const qty = order.filledQuantity > 0
        ? `${order.filledQuantity}/${order.quantity}`
        : `${order.quantity}`;
    const price = order.limitPrice !== null
        ? ` @ ${order.limitPrice.toFixed(2)}`
        : order.triggerPrice !== null
            ? ` trg ${order.triggerPrice.toFixed(2)}`
            : "";
    return `${order.side} ${order.type} ${qty}${price}`;
}

function badgeLabel(order: PlayerOrderView): string {
    const qty = order.filledQuantity > 0
        ? `${order.filledQuantity}/${order.quantity}`
        : `${order.quantity}`;
    return `${order.side === "Buy" ? "B" : "S"}·${TYPE_LABEL[order.type]}·${qty}`;
}

// Compact working-order badges for the grid-card bottom inlay — one badge per live order,
// colour-coded by order type, scrolling horizontally when they overflow.
export function WorkingOrderBadges({orders}: { orders: PlayerOrderView[] }) {
    if (orders.length === 0) return null;

    return (
        <aside className="ml-card-orders-inlay" aria-label={`${orders.length} working orders`}>
            <div className="ml-card-orders-scroll">
                {orders.map(order => (
                    <span key={order.orderID}
                          className={`ml-order-badge ml-order-badge--${order.type.toLowerCase()}`}
                          title={badgeTitle(order)}>
                        {badgeLabel(order)}
                    </span>
                ))}
            </div>
        </aside>
    );
}
