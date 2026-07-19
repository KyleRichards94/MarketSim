import {useEffect, useState} from "react";
import type {NewsWave} from "@/types/Sessions/NewsWave.ts";

// TurnBased wave ceremony: stories rise as cards while the sim is frozen; acknowledge (or the
// timed countdown) resumes the next turn. Cards then live on in the Market Wire via the usual
// edge-detect path on the boundary frame.
export function NewsWaveOverlay({wave, onAcknowledge, onDismiss}: {
    wave: NewsWave;
    onAcknowledge: () => void;
    onDismiss: () => void;
}) {
    const timed = wave.actionWindowMode === "Timed" && wave.actionWindowSeconds != null;
    const [secondsLeft, setSecondsLeft] = useState(wave.actionWindowSeconds ?? 0);

    useEffect(() => {
        if (!timed) return;
        setSecondsLeft(wave.actionWindowSeconds ?? 0);
        const started = Date.now();
        const totalMs = (wave.actionWindowSeconds ?? 0) * 1000;
        const id = window.setInterval(() => {
            const left = Math.max(0, Math.ceil((totalMs - (Date.now() - started)) / 1000));
            setSecondsLeft(left);
            if (left <= 0) {
                window.clearInterval(id);
                onDismiss();
            }
        }, 250);
        return () => window.clearInterval(id);
    }, [wave, timed, onDismiss]);

    const turnLabel = wave.totalTurns != null
        ? `Turn ${wave.turnIndex} / ${wave.totalTurns}`
        : `Turn ${wave.turnIndex}`;

    return (
        <div className="ml-modal-backdrop">
            <div className="ml-modal" role="dialog" aria-modal="true" style={{maxWidth: 520}}>
                <div className="d-flex align-items-baseline justify-content-between gap-2">
                    <h5 className="ml-section-title mb-0">News wave</h5>
                    <span className="ml-hint">{turnLabel}</span>
                </div>
                <p className="ml-hint mt-1 mb-3">
                    {timed
                        ? `Read the tape — market resumes in ${secondsLeft}s.`
                        : "Read the tape, then resume when ready."}
                </p>
                <div className="d-flex flex-column gap-2">
                    {wave.stories.map((story, index) => (
                        <article key={`${story.headline}-${index}`} className="ml-card p-2">
                            <div className="ml-symbol">{story.headline}</div>
                            <div className="ml-hint">
                                {story.direction} · mag {story.magnitude.toFixed(2)}
                            </div>
                            <p className="ml-news-body mt-1 mb-0">{story.details}</p>
                        </article>
                    ))}
                </div>
                {!timed && (
                    <button className="ml-btn-cta mt-3" type="button" onClick={onAcknowledge}>
                        Acknowledge & resume
                    </button>
                )}
            </div>
        </div>
    );
}
