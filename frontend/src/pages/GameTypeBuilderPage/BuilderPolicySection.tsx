import {InvalidFeedback} from "@/components/layout/Form/InvalidFeedback.tsx";
import {SESSION_POLICY_BOUNDS} from "@/lib/market/SessionPolicyBounds.ts";
import type {BuilderFieldKey} from "@/pages/GameTypeBuilderPage/builderFieldErrors.tsx";
import type {FormState} from "@/pages/GameTypeBuilderPage/formState.ts";
import type {DurationPolicy, SeedPolicy, TickRatePolicy} from "@/types/GameTypes/SessionDefinition.ts";
import type {ReactNode} from "react";

type SectionProps = {
    form: FormState;
    published: boolean;
    patch: (patch: Partial<FormState>) => void;
    fieldErrors: (field: BuilderFieldKey) => ReactNode;
};

export function BuilderPolicySection({form, published, patch, fieldErrors}: SectionProps) {
    return (
        <section className="agb-section">
            <h6 className="ml-section-title">Policies</h6>
            <div className="agb-policy-grid">
                <label className="agb-field">
                    <span>Seed</span>
                    <select className="form-select" value={form.seedPolicy} disabled={published}
                        onChange={(e) => patch({seedPolicy: e.target.value as SeedPolicy})}>
                        <option value="RandomPerRun">Random each run (free play)</option>
                        <option value="Fixed">Fixed (verifiable challenge)</option>
                    </select>
                </label>
                {form.seedPolicy === "Fixed" && (
                    <label className="agb-field">
                        <span>Fixed seed</span>
                        <div className="d-flex gap-2">
                            <div className="flex-grow-1">
                                <input className="form-control" type="number" name="FixedSeed" required min={0} step={1}
                                    value={form.fixedSeed} disabled={published}
                                    onChange={(e) => patch({fixedSeed: e.target.value})} placeholder="e.g. 20260118"/>
                                <InvalidFeedback>A fixed-seed game must pin the seed it runs.</InvalidFeedback>
                            </div>
                            <button type="button" className="ml-btn-outline" disabled={published}
                                onClick={() => patch({fixedSeed: String(Math.floor(Math.random() * Number.MAX_SAFE_INTEGER))})}>🎲</button>
                        </div>
                        {fieldErrors("FixedSeed")}
                    </label>
                )}

                <label className="agb-field">
                    <span>Horizon — sim seconds / tick</span>
                    <input className="form-control" type="number" name="SimSpanPerTickSeconds" required min={0.0001} step="any"
                        value={form.simSpanPerTickSeconds} disabled={published}
                        onChange={(e) => patch({simSpanPerTickSeconds: Number(e.target.value)})}/>
                    <InvalidFeedback>The horizon must be greater than zero.</InvalidFeedback>
                    {fieldErrors("SimSpan")}
                </label>

                {/* Player-layer knobs: never fingerprinted, so they stay editable after publish. */}
                <label className="agb-field">
                    <span>Starting cash ($)</span>
                    <input className="form-control" type="number" name="StartingCash" required
                        min={SESSION_POLICY_BOUNDS.minStartingCash} max={SESSION_POLICY_BOUNDS.maxStartingCash}
                        step={1000} value={form.startingCash}
                        onChange={(e) => patch({startingCash: Number(e.target.value)})}/>
                    <InvalidFeedback>
                        The bankroll must be between ${SESSION_POLICY_BOUNDS.minStartingCash.toLocaleString()} and ${SESSION_POLICY_BOUNDS.maxStartingCash.toLocaleString()}.
                    </InvalidFeedback>
                    {fieldErrors("StartingCash")}
                </label>
                <label className="agb-field">
                    <span>Max trades / run</span>
                    <input className="form-control" type="number" name="MaxTradesPerRun" required
                        min={SESSION_POLICY_BOUNDS.minTradesPerRun} max={SESSION_POLICY_BOUNDS.maxTradesPerRun}
                        step={1} value={form.maxTradesPerRun}
                        onChange={(e) => patch({maxTradesPerRun: Number(e.target.value)})}/>
                    <InvalidFeedback>
                        The trade cap must be between {SESSION_POLICY_BOUNDS.minTradesPerRun} and {SESSION_POLICY_BOUNDS.maxTradesPerRun.toLocaleString()}.
                    </InvalidFeedback>
                    {fieldErrors("MaxTrades")}
                </label>

                <label className="agb-field">
                    <span>Tick-rate policy</span>
                    <select className="form-select" value={form.tickRatePolicy}
                        onChange={(e) => patch({tickRatePolicy: e.target.value as TickRatePolicy})}>
                        <option value="UserControlled">User-controlled</option>
                        <option value="Locked">Locked</option>
                    </select>
                </label>
                <label className="agb-field">
                    <span>Opening tick rate (ms)</span>
                    <input className="form-control" type="number" name="TickRateMs" required
                        min={SESSION_POLICY_BOUNDS.minTickRateMs} max={SESSION_POLICY_BOUNDS.maxTickRateMs}
                        step={SESSION_POLICY_BOUNDS.tickRateStepMs} value={form.tickRateMs}
                        onChange={(e) => patch({tickRateMs: Number(e.target.value)})}/>
                    <InvalidFeedback>
                        Pacing must be between {SESSION_POLICY_BOUNDS.minTickRateMs}ms and {SESSION_POLICY_BOUNDS.maxTickRateMs}ms.
                    </InvalidFeedback>
                    {fieldErrors("TickRate")}
                </label>

                <label className="agb-field">
                    <span>Duration</span>
                    <select className="form-select" value={form.durationPolicy} disabled={published}
                        onChange={(e) => patch({durationPolicy: e.target.value as DurationPolicy})}>
                        <option value="Unbounded">Unbounded</option>
                        <option value="TickBudget">Tick budget</option>
                    </select>
                </label>
                {form.durationPolicy === "TickBudget" && (
                    <label className="agb-field">
                        <span>Tick budget</span>
                        <input className="form-control" type="number" name="TickBudget" required min={1} step={1}
                            value={form.tickBudget} disabled={published}
                            onChange={(e) => patch({tickBudget: e.target.value})} placeholder="1200"/>
                        <InvalidFeedback>A tick-budgeted game needs a budget of at least one tick.</InvalidFeedback>
                        {fieldErrors("TickBudget")}
                    </label>
                )}

                {form.seedPolicy === "Fixed" && (
                    <label className="agb-field">
                        <span>Sim start (pins timestamps)</span>
                        <input className="form-control" type="datetime-local" name="SimStartTime"
                            value={form.simStartTime} disabled={published}
                            onChange={(e) => patch({simStartTime: e.target.value})}/>
                        {fieldErrors("SimStart")}
                    </label>
                )}
            </div>
            {form.seedPolicy === "Fixed" && (
                <p className="ml-hint mt-1">A fixed-seed game needs a sim start and a tick budget before it can be published.</p>
            )}
        </section>
    );
}
