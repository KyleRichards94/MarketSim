import type {PlayerOrderView} from "@/types/Sessions/Orders.ts";

export type OrderRowVariant = "ticket" | "sidebar";

function orderDetail(order: PlayerOrderView, variant: OrderRowVariant): string {
    if (variant === "sidebar") {
        let detail = `${order.symbol} ${order.filledQuantity}/${order.quantity}`;
        if (order.limitPrice !== null) detail += ` lim ${order.limitPrice.toFixed(2)}`;
        if (order.triggerPrice !== null) detail += ` trg ${order.triggerPrice.toFixed(2)}`;
        return detail;
    }

    const priceLabel = order.averageFillPrice !== null
        ? `@ ${order.averageFillPrice.toFixed(2)}`
        : order.limitPrice !== null
            ? `lim ${order.limitPrice.toFixed(2)}`
            : order.triggerPrice !== null
                ? `trg ${order.triggerPrice.toFixed(2)}`
                : "";

    return `${order.filledQuantity}/${order.quantity}${priceLabel ? ` ${priceLabel}` : ""}`;
}

function statusLabel(status: PlayerOrderView["status"]): string {
    switch (status) {
        case "PartiallyFilled": return "partial";
        case "Working": return "working";
        default: return status.toLowerCase();
    }
}

// One order at its latest lifecycle state. The ticket variant shows fill progress and status;
// the sidebar variant shows symbol and working-order pricing at a glance.
export function OrderRow({order, variant, onCancel}: {
    order: PlayerOrderView;
    variant: OrderRowVariant;
    onCancel?: () => void;
}) {
    const title = variant === "sidebar" ? order.type : order.reason ?? undefined;

    return (
        <div className="ml-order-row" title={title}>
            <span className={`side ${order.side === "Buy" ? "up" : "down"}`}>
                {order.side === "Buy" ? "B" : "S"}
            </span>
            <span className="detail">{orderDetail(order, variant)}</span>
            {variant === "ticket" && (
                <span className={`status status-${order.status.toLowerCase()}`}>{statusLabel(order.status)}</span>
            )}
            {onCancel && (
                <button className="ml-order-cancel"
                        aria-label={variant === "sidebar" ? `Cancel ${order.symbol} order` : "Cancel order"}
                        title="Cancel order"
                        onClick={onCancel}>
                    ×
                </button>
            )}
        </div>
    );
}
