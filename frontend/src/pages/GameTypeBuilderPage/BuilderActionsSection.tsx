import {FingerprintPanel} from "@/pages/GameTypeBuilderPage/FingerprintPanel.tsx";
import type {ScenarioFingerprint} from "@/types/GameTypes/ScenarioFingerprint.ts";

type ActionsSectionProps = {
    savedId: string | null;
    busy: "save" | "preview" | "publish" | "backplate" | null;
    loading: boolean;
    fingerprint: ScenarioFingerprint | null;
    onPreview: () => void;
    onPublish: () => void;
};

export function BuilderActionsSection({savedId, busy, loading, fingerprint, onPreview, onPublish}: ActionsSectionProps) {
    const isBusy = busy !== null || loading;

    return (
        <section className="agb-section">
            <div className="d-flex gap-2 flex-wrap">
                <button type="submit" className="ml-btn-cta" disabled={isBusy}>
                    {busy === "save" ? "Saving…" : savedId ? "Save changes" : "Save draft"}
                </button>
                <button type="button" className="ml-btn-outline" onClick={onPreview} disabled={isBusy || !savedId}>
                    {busy === "preview" ? "Running…" : "Preview scenario"}
                </button>
                <button type="button" className="ml-btn-outline" onClick={onPublish} disabled={isBusy || !savedId}>
                    {busy === "publish" ? "Publishing…" : "Publish"}
                </button>
                {!savedId && <span className="ml-hint align-self-center">Save a draft to preview or publish.</span>}
            </div>

            {fingerprint && <FingerprintPanel fingerprint={fingerprint}/>}
        </section>
    );
}
