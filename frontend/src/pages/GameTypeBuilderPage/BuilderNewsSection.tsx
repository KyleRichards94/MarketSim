import {InvalidFeedback} from "@/components/layout/Form/InvalidFeedback.tsx";
import type {BuilderFieldKey} from "@/pages/GameTypeBuilderPage/builderFieldErrors.tsx";
import type {FormState} from "@/pages/GameTypeBuilderPage/formState.ts";
import type {ActionWindowMode, NewsMode} from "@/types/GameTypes/SessionDefinition.ts";
import type {ReactNode} from "react";

type SectionProps = {
    form: FormState;
    published: boolean;
    patch: (patch: Partial<FormState>) => void;
    fieldErrors: (field: BuilderFieldKey) => ReactNode;
};

export function BuilderNewsSection({form, published, patch, fieldErrors}: SectionProps) {
    const turnsHint = form.durationPolicy === "TickBudget" && form.tickBudget !== "" && form.ticksPerTurn !== ""
        ? Math.floor(Number(form.tickBudget) / Number(form.ticksPerTurn))
        : null;

    return (
        <section className="agb-section">
            <h6 className="ml-section-title">News delivery</h6>
            <div className="agb-policy-grid">
                <label className="agb-field">
                    <span>Mode</span>
                    <select className="form-select" name="NewsMode" value={form.newsMode} disabled={published}
                        onChange={(e) => patch({newsMode: e.target.value as NewsMode})}>
                        <option value="OpenRandom">Open Random — the continuous tape</option>
                        <option value="TurnBased">Turn-Based — news in waves</option>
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
                {form.newsMode === "TurnBased" && (
                    <>
                        <label className="agb-field">
                            <span>Ticks per turn</span>
                            <input className="form-control" type="number" name="TicksPerTurn"
                                min={1} max={100000} step={1} value={form.ticksPerTurn} disabled={published}
                                onChange={(e) => patch({ticksPerTurn: e.target.value})} required/>
                            <InvalidFeedback>Must be between 1 and 100,000.</InvalidFeedback>
                            {fieldErrors("TicksPerTurn")}
                        </label>
                        <label className="agb-field">
                            <span>Stories per wave</span>
                            <input className="form-control" type="number" name="StoriesPerWave"
                                min={1} max={12} step={1} value={form.storiesPerWave} disabled={published}
                                onChange={(e) => patch({storiesPerWave: e.target.value})} required/>
                            <InvalidFeedback>Must be between 1 and 12.</InvalidFeedback>
                            {fieldErrors("StoriesPerWave")}
                        </label>
                        <label className="agb-field">
                            <span>Action window</span>
                            <select className="form-select" name="ActionWindowMode" value={form.actionWindowMode}
                                disabled={published}
                                onChange={(e) => patch({actionWindowMode: e.target.value as ActionWindowMode})}>
                                <option value="PlayerPaced">Player-paced — freeze until acknowledge</option>
                                <option value="Timed">Timed — bounded slow-mo window</option>
                            </select>
                            {fieldErrors("ActionWindowMode")}
                        </label>
                        {form.actionWindowMode === "Timed" && (
                            <label className="agb-field">
                                <span>Window — seconds</span>
                                <input className="form-control" type="number" name="ActionWindowSeconds"
                                    min={1} max={600} step={1} value={form.actionWindowSeconds} disabled={published}
                                    onChange={(e) => patch({actionWindowSeconds: e.target.value})} required/>
                                <InvalidFeedback>Must be between 1 and 600 seconds.</InvalidFeedback>
                                {fieldErrors("ActionWindowSeconds")}
                            </label>
                        )}
                    </>
                )}
            </div>
            <p className="ml-hint mt-1">
                {form.newsMode === "None"
                    ? "A clean deterministic tape — the shock engine never fires; the Market Wire stays silent. The benchmark mode for bot runs."
                    : form.newsMode === "TurnBased"
                        ? `The market runs in turns, then a wave of stories freezes play so you can read. Arrival shapes the digest; the pause does not.${turnsHint !== null && Number.isFinite(turnsHint) ? ` Budget ≈ ${turnsHint} turns.` : ""}`
                        : "Seeded shocks trickle in continuously — on average one per ticker per N ticks. Arrival shapes the market, so mode and cadence re-fingerprint the scenario."}
            </p>
        </section>
    );
}
