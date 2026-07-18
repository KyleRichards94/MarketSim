import type {ScenarioFingerprint} from "@/types/GameTypes/ScenarioFingerprint.ts";

// The dry-run / publish result: the baseline digest (the fairness proof) and the opening tape —
// "this is the exact market players will face."
export function FingerprintPanel({fingerprint}: { fingerprint: ScenarioFingerprint }) {
    return (
        <div className="agb-fingerprint mt-3">
            <div className="ml-stat-row">
                <span className="ml-stat"><span className="label">baseline digest</span>
                    <span className="value">{fingerprint.baselineDigest ? fingerprint.baselineDigest.slice(0, 16).toLowerCase() + "…" : "— (not a fixed baseline)"}</span></span>
                <span className="ml-stat"><span className="label">seed</span><span className="value">{fingerprint.resolvedSeed}</span></span>
                {fingerprint.persisted && <span className="ml-stat"><span className="label">status</span><span className="value">pinned</span></span>}
            </div>
            <h6 className="ml-section-title mt-2">Opening tape</h6>
            <div className="agb-tape">
                {fingerprint.openingTape.map((quote) => (
                    <span className="agb-tape-quote" key={quote.symbol}>
                        <span className="ml-symbol">{quote.symbol}</span>
                        <span className="ml-price">{quote.lastPrice.toFixed(2)}</span>
                    </span>
                ))}
            </div>
        </div>
    );
}
