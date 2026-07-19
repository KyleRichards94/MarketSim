import {Link} from "react-router-dom";
import type {PortfolioView} from "@/types/Sessions/Portfolio.ts";

// Shown when the run's tick budget is spent: the final, persisted result. Spectators just
// get the closing notice.
export function RunResultsOverlay({portfolio}: { portfolio: PortfolioView | null }) {
    const sessionPnL = portfolio ? portfolio.equity - portfolio.startingCash : null;
    const pnlPct = portfolio && portfolio.startingCash > 0
        ? ((portfolio.equity - portfolio.startingCash) / portfolio.startingCash) * 100
        : null;

    return (
        <div className="ml-modal-backdrop">
            <div className="ml-modal" role="dialog" aria-modal="true" style={{maxWidth: 420}}>
                <h5 className="ml-section-title">Session ended</h5>
                {portfolio ? (
                    <>
                        <div className="ml-price mt-2">
                            {portfolio.equity.toLocaleString(undefined, {style: "currency", currency: "USD"})}
                        </div>
                        <div className="ml-hint">final equity</div>
                        <div className="ml-portfolio-stat mt-3">
                            <span>Session P&L</span>
                            <span className={sessionPnL !== null && sessionPnL < 0 ? "ml-change down" : "ml-change up"}>
                                {sessionPnL?.toLocaleString(undefined, {style: "currency", currency: "USD"})}
                                {pnlPct !== null && ` (${pnlPct >= 0 ? "+" : ""}${pnlPct.toFixed(2)}%)`}
                            </span>
                        </div>
                        <div className="ml-portfolio-stat">
                            <span>Buys used</span>
                            <span>{portfolio.tradesUsed.toLocaleString()} / {portfolio.maxTradesPerRun.toLocaleString()}</span>
                        </div>
                        <p className="ml-hint mt-3">Your result is final — it's on the board now.</p>
                    </>
                ) : (
                    <p className="ml-hint mt-2">This run reached its tick budget. Thanks for watching.</p>
                )}
                <Link className="ml-btn-cta d-inline-block mt-2" to="/play">Back to the lobby</Link>
            </div>
        </div>
    );
}
