import type {MarketTick, PriceLevelView, TradeView} from "@/types/Sessions/MarketTick.ts";

// The live book readout inside the trading modal: top-of-book depth ladders side by side
// (bids left, asks right, depth bars scaled to the deepest visible level) with the rolling
// trade feed underneath. Purely presentational — the frame carries the levels and the price
// history cache carries the trade memory.
const VISIBLE_DEPTH_LEVELS = 8;
const VISIBLE_TRADES = 12;

interface OrderBookPanelProps {
    instrument: MarketTick;
    trades: TradeView[];
}

export function OrderBookPanel({instrument, trades}: OrderBookPanelProps) {
    const visibleBids = instrument.bids.slice(0, VISIBLE_DEPTH_LEVELS);
    const visibleAsks = instrument.asks.slice(0, VISIBLE_DEPTH_LEVELS);

    // One scale across both sides so bid/ask depth reads comparably.
    const deepestQuantity = Math.max(
        1, ...visibleBids.map(level => level.quantity), ...visibleAsks.map(level => level.quantity));

    return (
        <div className="ml-book">
            <h6 className="ml-section-title">Order book</h6>
            <div className="row g-2">
                <div className="col-6">
                    <BookSide side="bid" levels={visibleBids} deepestQuantity={deepestQuantity}/>
                </div>
                <div className="col-6">
                    <BookSide side="ask" levels={visibleAsks} deepestQuantity={deepestQuantity}/>
                </div>
            </div>

            <h6 className="ml-section-title mt-3">Recent trades</h6>
            <TradeFeed trades={trades}/>
        </div>
    );
}

// One side of the ladder. The depth bar grows from the spread outward: bids fill from the
// right edge, asks from the left, mirroring a classic vertical book split.
function BookSide({side, levels, deepestQuantity}: {
    side: "bid" | "ask";
    levels: PriceLevelView[];
    deepestQuantity: number;
}) {
    return (
        <div>
            <div className={`ml-book-header ${side}`}>{side === "bid" ? "bids" : "asks"}</div>
            {levels.length === 0 && <div className="ml-hint">no depth</div>}
            {levels.map((level, _LevelIndex) => (
                <div className={`ml-book-row ${side}`} key={_LevelIndex}>
                    <span className="ml-depth-bar"
                          style={{width: `${(level.quantity / deepestQuantity) * 100}%`}}/>
                    <span className="price">{level.price.toFixed(2)}</span>
                    <span className="qty">{level.quantity.toLocaleString()}</span>
                </div>
            ))}
        </div>
    );
}

// The rolling prints, newest first, coloured by aggressor side.
function TradeFeed({trades}: { trades: TradeView[] }) {
    const newestFirst = trades.slice(-VISIBLE_TRADES).reverse();

    if (newestFirst.length === 0)
        return <div className="ml-hint">waiting for prints…</div>;

    return (
        <div className="ml-trade-feed">
            {newestFirst.map((trade, _TradeIndex) => (
                <div className={`ml-trade-row ${trade.aggressorSide === "Buy" ? "up" : "down"}`}
                     key={_TradeIndex}>
                    <span>{trade.aggressorSide === "Buy" ? "▲" : "▼"}</span>
                    <span>{trade.price.toFixed(2)}</span>
                    <span>{trade.quantity.toLocaleString()}</span>
                    <span className="time">{new Date(trade.executedAt).toLocaleTimeString()}</span>
                </div>
            ))}
        </div>
    );
}
