import {useState} from "react";

// The buy/sell placeholder ticket. Lays out the eventual order entry — quantity plus market
// buy-at-ask / sell-at-bid — but the buttons stay disabled until the portfolio/order service
// exists. Keeping the real layout now means wiring it later is a handler swap, not a redesign.
interface TradeTicketPanelProps {
    bestBid: number | undefined;
    bestAsk: number | undefined;
}

export function TradeTicketPanel({bestBid, bestAsk}: TradeTicketPanelProps) {
    const [quantity, setQuantity] = useState(100);

    return (
        <div className="ml-ticket">
            <h6 className="ml-section-title">Trade</h6>
            <div className="d-flex align-items-center gap-2">
                <label className="ml-hint" htmlFor="ticket-quantity">qty</label>
                <input id="ticket-quantity" className="ml-input-dashed ml-ticket-qty" type="number"
                       min={1} value={quantity}
                       onChange={(e) => setQuantity(Math.max(1, Number(e.currentTarget.value)))}/>
            </div>
            <div className="d-flex gap-2 mt-2">
                <button className="ml-ticket-btn buy" disabled title="Order routing coming soon">
                    Buy {bestAsk !== undefined ? `@ ${bestAsk.toFixed(2)}` : ""}
                </button>
                <button className="ml-ticket-btn sell" disabled title="Order routing coming soon">
                    Sell {bestBid !== undefined ? `@ ${bestBid.toFixed(2)}` : ""}
                </button>
            </div>
            <div className="ml-hint mt-2">order routing arrives with the portfolio service</div>
        </div>
    );
}
