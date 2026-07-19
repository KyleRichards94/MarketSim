import {useEffect, useState} from "react";
import {Link} from "react-router-dom";
import {useAuth} from "@/components/layout/Auth/AuthProvider.tsx";
import {GetLeaderboard} from "@/lib/api/GameTypes/GameTypesApi.ts";
import {userIdFromToken} from "@/lib/auth/jwt.ts";
import type {PortfolioView} from "@/types/Sessions/Portfolio.ts";

// Shown when the run's tick budget is spent: the final, persisted result. Spectators just
// get the closing notice. For a published game-type, fetch the board and show placement.
export function RunResultsOverlay({portfolio, definitionId}: {
    portfolio: PortfolioView | null;
    definitionId: string | null;
}) {
    const {accessToken} = useAuth();
    const [placement, setPlacement] = useState<{rank: number; of: number} | null>(null);

    useEffect(() => {
        if (!definitionId || !portfolio) return;

        const userId = userIdFromToken(accessToken);
        if (!userId) return;

        let cancelled = false;
        GetLeaderboard(definitionId).then(result => {
            if (cancelled || !result.ok) return;
            const rank = result.data.entries.findIndex(entry => entry.userId === userId);
            if (rank >= 0)
                setPlacement({rank: rank + 1, of: result.data.totalParticipants});
        });

        return () => { cancelled = true; };
    }, [definitionId, portfolio, accessToken]);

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
                        {placement ? (
                            <p className="ml-section-title mt-3 mb-0">
                                You placed #{placement.rank} of {placement.of}.
                            </p>
                        ) : definitionId ? (
                            <p className="ml-hint mt-3">Your result is final — it's on the board now.</p>
                        ) : (
                            <p className="ml-hint mt-3">Your result is final.</p>
                        )}
                    </>
                ) : (
                    <p className="ml-hint mt-2">This run reached its tick budget. Thanks for watching.</p>
                )}
                <Link className="ml-btn-cta d-inline-block mt-2" to="/play">Back to the lobby</Link>
            </div>
        </div>
    );
}
