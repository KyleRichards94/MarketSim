import {InvalidFeedback} from "@/components/layout/Form/InvalidFeedback.tsx";
import type {BuilderFieldKey} from "@/pages/GameTypeBuilderPage/builderFieldErrors.tsx";
import type {FormState} from "@/pages/GameTypeBuilderPage/formState.ts";
import type {NewsMode} from "@/types/GameTypes/SessionDefinition.ts";
import type {ReactNode} from "react";

type SectionProps = {
    form: FormState;
    published: boolean;
    patch: (patch: Partial<FormState>) => void;
    fieldErrors: (field: BuilderFieldKey) => ReactNode;
};

export function BuilderNewsSection({form, published, patch, fieldErrors}: SectionProps) {
    return (
        <section className="agb-section">
            <h6 className="ml-section-title">News delivery</h6>
            <div className="agb-policy-grid">
                <label className="agb-field">
                    <span>Mode</span>
                    <select className="form-select" name="NewsMode" value={form.newsMode} disabled={published}
                        onChange={(e) => patch({newsMode: e.target.value as NewsMode})}>
                        <option value="OpenRandom">Open Random — the continuous tape</option>
                        <option value="None">None — pure numbers, no news</option>
                    </select>
                    {fieldErrors("NewsMode")}
                </label>
                {form.newsMode === "OpenRandom" && (
                    <label className="agb-field">
                        <span>Spawn cadence — ticks per shock</span>
                        <input className="form-control" type="number" name="NewsSpawnIntervalTicks"
                            min={1} max={100000} step={1} value={form.newsSpawnIntervalTicks} disabled={published}
                            onChange={(e) => patch({newsSpawnIntervalTicks: e.target.value})}
                            placeholder="120 (classic)"/>
                        <InvalidFeedback>Cadence must be between 1 and 100,000 ticks.</InvalidFeedback>
                        {fieldErrors("NewsSpawnInterval")}
                    </label>
                )}
            </div>
            <p className="ml-hint mt-1">
                {form.newsMode === "None"
                    ? "A clean deterministic tape — the shock engine never fires; the Market Wire stays silent. The benchmark mode for bot runs."
                    : "Seeded shocks trickle in continuously — on average one per ticker per N ticks. Arrival shapes the market, so mode and cadence re-fingerprint the scenario."}
            </p>
        </section>
    );
}
