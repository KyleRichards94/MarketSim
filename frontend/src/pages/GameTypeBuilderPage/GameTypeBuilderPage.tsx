import { useEffect, useMemo, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { AssetPoolBoard } from "@/components/admin/AssetPoolBoard.tsx";
import {
    BackplateUrl,
    ClearBackplate,
    CreateDefinition,
    GetDefinition,
    PreviewDefinition,
    PublishDefinition,
    UpdateDefinition,
    UploadBackplate,
} from "@/lib/api/GameTypes/GameTypesApi.ts";
import type { UpsertSessionDefinitionRequest } from "@/types/GameTypes/UpsertSessionDefinitionRequest.ts";
import type { DurationPolicy, NewsMode, SeedPolicy, TickRatePolicy } from "@/types/GameTypes/SessionDefinition.ts";
import type { ScenarioFingerprint } from "@/types/GameTypes/ScenarioFingerprint.ts";
import type { ErrorResponse } from "@/lib/api/MarketSimApiAccess.ts";
import { ValidationForm } from "@/components/layout/Form/ValidationForm.tsx";
import { InvalidFeedback } from "@/components/layout/Form/InvalidFeedback.tsx";
import { ListErrors } from "@/components/layout/Form/ListErrors.tsx";
import { SESSION_POLICY_BOUNDS } from "@/lib/market/SessionPolicyBounds.ts";

// The empty draft a fresh builder opens on. Defaults mirror the "Free Play" shape — a random,
// unbounded, user-paced sandbox — which the admin then shapes into a challenge.
const BLANK: FormState = {
    name: "",
    description: "",
    seedPolicy: "RandomPerRun",
    fixedSeed: "",
    simSpanPerTickSeconds: 1,
    tickRatePolicy: "UserControlled",
    tickRateMs: 500,
    durationPolicy: "Unbounded",
    tickBudget: "",
    simStartTime: "",
    universeSymbols: [],
    newsMode: "OpenRandom",
    newsSpawnIntervalTicks: "",
};

type FormState = {
    name: string;
    description: string;
    seedPolicy: SeedPolicy;
    fixedSeed: string;
    simSpanPerTickSeconds: number;
    tickRatePolicy: TickRatePolicy;
    tickRateMs: number;
    durationPolicy: DurationPolicy;
    tickBudget: string;
    simStartTime: string;
    universeSymbols: string[];
    newsMode: NewsMode;
    newsSpawnIntervalTicks: string;
};

export function GameTypeBuilderPage() {
    const { id: routeId } = useParams();
    const navigate = useNavigate();

    const [form, setForm] = useState<FormState>(BLANK);
    const [savedId, setSavedId] = useState<string | null>(routeId ?? null);
    const [published, setPublished] = useState(false);
    const [loading, setLoading] = useState<boolean>(Boolean(routeId));
    const [busy, setBusy] = useState<string | null>(null);
    // The server's failure, kept whole: `errors` feeds the per-field <ListErrors>, `detail` the
    // banner. Validation failures come back as a flat string[] naming the offending property.
    const [error, setError] = useState<ErrorResponse | null>(null);
    const [notice, setNotice] = useState<string | null>(null);
    const [fingerprint, setFingerprint] = useState<ScenarioFingerprint | null>(null);
    // The stored art ref — outside FormState on purpose: it saves through its own endpoints the
    // moment a file is picked, not with the form (and so never touches the immutability guard).
    const [backplateRef, setBackplateRef] = useState<string | null>(null);

    // Edit mode: hydrate from the ADMIN detail read. It must not come from the public catalogue —
    // that withholds fixedSeed/simStartTime, so a save would post them back as null and the
    // server's immutability guard would (correctly) reject the edit as a market change.
    useEffect(() => {
        if (!routeId) return;
        let _Cancelled = false;

        GetDefinition(routeId).then((result) => {
            if (_Cancelled) return;
            if (result.ok) {
                const _Definition = result.data;
                setForm({
                    name: _Definition.name,
                    description: _Definition.description,
                    seedPolicy: _Definition.seedPolicy as SeedPolicy,
                    fixedSeed: _Definition.fixedSeed?.toString() ?? "",
                    simSpanPerTickSeconds: _Definition.simSpanPerTickSeconds,
                    tickRatePolicy: _Definition.tickRatePolicy as TickRatePolicy,
                    tickRateMs: _Definition.tickRateMs,
                    durationPolicy: _Definition.durationPolicy as DurationPolicy,
                    tickBudget: _Definition.tickBudget?.toString() ?? "",
                    // <input type="datetime-local"> wants exactly "YYYY-MM-DDTHH:mm".
                    simStartTime: _Definition.simStartTime?.slice(0, 16) ?? "",
                    universeSymbols: _Definition.universeSymbols,
                    newsMode: _Definition.newsMode as NewsMode,
                    newsSpawnIntervalTicks: _Definition.newsSpawnIntervalTicks?.toString() ?? "",
                });
                setPublished(_Definition.isPublished);
                setBackplateRef(_Definition.backplateImageRef);
            } else {
                setNotice(result.error.detail ?? "Failed to load the game-type.");
            }
            setLoading(false);
        });

        return () => { _Cancelled = true; };
    }, [routeId]);

    function Patch(patch: Partial<FormState>) {
        setForm((previous) => ({ ...previous, ...patch }));
        // Any market-shaping edit invalidates the last preview.
        setFingerprint(null);
    }

    const request: UpsertSessionDefinitionRequest = useMemo(() => ({
        name: form.name.trim(),
        description: form.description.trim(),
        seedPolicy: form.seedPolicy,
        fixedSeed: form.seedPolicy === "Fixed" && form.fixedSeed !== "" ? Number(form.fixedSeed) : null,
        simSpanPerTickSeconds: Number(form.simSpanPerTickSeconds),
        tickRatePolicy: form.tickRatePolicy,
        tickRateMs: Number(form.tickRateMs),
        durationPolicy: form.durationPolicy,
        tickBudget: form.durationPolicy === "TickBudget" && form.tickBudget !== "" ? Number(form.tickBudget) : null,
        simStartTime: form.simStartTime !== "" ? form.simStartTime : null,
        universeSymbols: form.universeSymbols.length > 0 ? form.universeSymbols : null,
        newsMode: form.newsMode,
        newsSpawnIntervalTicks: form.newsMode === "OpenRandom" && form.newsSpawnIntervalTicks !== ""
            ? Number(form.newsSpawnIntervalTicks)
            : null,
    }), [form]);

    function Fail(prefix: string, apiError: ErrorResponse) {
        setError(apiError);
        setNotice(`${prefix}: ${apiError.detail ?? apiError.code ?? "unknown error"}`);
    }

    function ClearErrors() {
        setError(null);
        setNotice(null);
    }

    // Field-level server messages: FluentValidation names the property in the message text.
    const fieldErrors = (property: string) =>
        error ? <ListErrors errors={error.errors ?? []} filter={(message) => message.includes(property)} /> : null;

    // Submitted through ValidationForm, which stamps `was-validated` so the browser's native
    // validity (required / min / max on each input) surfaces the <InvalidFeedback> messages
    // before we ever hit the API.
    async function Save(submitEvent: React.FormEvent<HTMLFormElement>) {
        if (!submitEvent.currentTarget.checkValidity()) return;

        setBusy("save");
        ClearErrors();
        if (savedId) {
            const _Result = await UpdateDefinition(savedId, request);
            if (!_Result.ok) Fail("Save failed", _Result.error);
        } else {
            const _Result = await CreateDefinition(request);
            if (_Result.ok) {
                setSavedId(_Result.data);
                navigate(`/admin/game-types/${_Result.data}`, { replace: true });
            } else {
                Fail("Create failed", _Result.error);
            }
        }
        setBusy(null);
    }

    // Preview/publish operate on the persisted row, so save first, then act on the id.
    async function Preview() {
        if (!savedId) return;
        setBusy("preview");
        ClearErrors();
        const _Result = await PreviewDefinition(savedId);
        if (_Result.ok) setFingerprint(_Result.data);
        else Fail("Preview failed", _Result.error);
        setBusy(null);
    }

    // Art uploads/clears immediately against the saved row (a picked file IS the intent); the
    // fresh ref renders straight back as the preview.
    async function HandleBackplatePicked(file: File | undefined) {
        if (!file || !savedId) return;
        setBusy("backplate");
        ClearErrors();
        const _Result = await UploadBackplate(savedId, file);
        if (_Result.ok) setBackplateRef(_Result.data);
        else Fail("Image upload failed", _Result.error);
        setBusy(null);
    }

    async function HandleBackplateCleared() {
        if (!savedId) return;
        setBusy("backplate");
        ClearErrors();
        const _Result = await ClearBackplate(savedId);
        if (_Result.ok) setBackplateRef(null);
        else Fail("Image removal failed", _Result.error);
        setBusy(null);
    }

    async function Publish() {
        if (!savedId) return;
        setBusy("publish");
        ClearErrors();
        const _Result = await PublishDefinition(savedId);
        if (_Result.ok) {
            setFingerprint(_Result.data);
            setPublished(_Result.data.persisted);
        } else {
            Fail("Publish failed", _Result.error);
        }
        setBusy(null);
    }

    if (loading) return <p className="ml-hint p-4">Loading game-type…</p>;

    return (
        <ValidationForm className="agb-builder p-4" onSubmit={Save}>
            <div className="d-flex align-items-center justify-content-between flex-wrap gap-2">
                <h1 className="ml-brand mb-0">{savedId ? "Edit game-type" : "New game-type"}</h1>
                <button type="button" className="ml-btn-outline" onClick={() => navigate("/admin/game-types")}>← All game-types</button>
            </div>

            {published && (
                <div className="agb-published-banner mt-3">
                    Published — its market inputs are locked. Name, description and pacing can still change;
                    altering the market means a new game-type.
                </div>
            )}
            {notice && <div className="ml-ticket-error mt-3">{notice}</div>}

            {/* --- Basics --- */}
            <section className="agb-section">
                <h6 className="ml-section-title">Basics</h6>
                <label className="agb-field">
                    <span>Name</span>
                    <input className="form-control" name="Name" required maxLength={SESSION_POLICY_BOUNDS.maxNameLength}
                        value={form.name} onChange={(e) => Patch({ name: e.target.value })} placeholder="Day Trader Sprint" />
                    <InvalidFeedback>Please name the game-type.</InvalidFeedback>
                    {fieldErrors("Name")}
                </label>
                <label className="agb-field">
                    <span>Description</span>
                    <textarea className="form-control" name="Description" rows={2} required maxLength={SESSION_POLICY_BOUNDS.maxDescriptionLength}
                        value={form.description} onChange={(e) => Patch({ description: e.target.value })} placeholder="What makes this game-type distinct…" />
                    <InvalidFeedback>Please describe what makes this game-type distinct.</InvalidFeedback>
                    {fieldErrors("Description")}
                </label>
            </section>

            {/* --- Policy panel --- */}
            <section className="agb-section">
                <h6 className="ml-section-title">Policies</h6>
                <div className="agb-policy-grid">
                    <label className="agb-field">
                        <span>Seed</span>
                        <select className="form-select" value={form.seedPolicy} disabled={published} onChange={(e) => Patch({ seedPolicy: e.target.value as SeedPolicy })}>
                            <option value="RandomPerRun">Random each run (free play)</option>
                            <option value="Fixed">Fixed (verifiable challenge)</option>
                        </select>
                    </label>
                    {form.seedPolicy === "Fixed" && (
                        <label className="agb-field">
                            <span>Fixed seed</span>
                            <div className="d-flex gap-2">
                                {/* The feedback must sit as a SIBLING of the input for Bootstrap's
                                    `:invalid ~ .invalid-feedback` rule to reveal it. */}
                                <div className="flex-grow-1">
                                    <input className="form-control" type="number" name="FixedSeed" required min={0} step={1}
                                        value={form.fixedSeed} disabled={published}
                                        onChange={(e) => Patch({ fixedSeed: e.target.value })} placeholder="e.g. 20260118" />
                                    <InvalidFeedback>A fixed-seed game must pin the seed it runs.</InvalidFeedback>
                                </div>
                                <button type="button" className="ml-btn-outline" disabled={published}
                                    onClick={() => Patch({ fixedSeed: String(Math.floor(Math.random() * Number.MAX_SAFE_INTEGER)) })}>🎲</button>
                            </div>
                            {fieldErrors("FixedSeed")}
                        </label>
                    )}

                    <label className="agb-field">
                        <span>Horizon — sim seconds / tick</span>
                        <input className="form-control" type="number" name="SimSpanPerTickSeconds" required min={0.0001} step="any"
                            value={form.simSpanPerTickSeconds} disabled={published}
                            onChange={(e) => Patch({ simSpanPerTickSeconds: Number(e.target.value) })} />
                        <InvalidFeedback>The horizon must be greater than zero.</InvalidFeedback>
                        {fieldErrors("SimSpan")}
                    </label>

                    <label className="agb-field">
                        <span>Tick-rate policy</span>
                        <select className="form-select" value={form.tickRatePolicy} onChange={(e) => Patch({ tickRatePolicy: e.target.value as TickRatePolicy })}>
                            <option value="UserControlled">User-controlled</option>
                            <option value="Locked">Locked</option>
                        </select>
                    </label>
                    <label className="agb-field">
                        <span>Opening tick rate (ms)</span>
                        <input className="form-control" type="number" name="TickRateMs" required
                            min={SESSION_POLICY_BOUNDS.minTickRateMs} max={SESSION_POLICY_BOUNDS.maxTickRateMs}
                            step={SESSION_POLICY_BOUNDS.tickRateStepMs} value={form.tickRateMs}
                            onChange={(e) => Patch({ tickRateMs: Number(e.target.value) })} />
                        <InvalidFeedback>
                            Pacing must be between {SESSION_POLICY_BOUNDS.minTickRateMs}ms and {SESSION_POLICY_BOUNDS.maxTickRateMs}ms.
                        </InvalidFeedback>
                        {fieldErrors("TickRate")}
                    </label>

                    <label className="agb-field">
                        <span>Duration</span>
                        <select className="form-select" value={form.durationPolicy} disabled={published} onChange={(e) => Patch({ durationPolicy: e.target.value as DurationPolicy })}>
                            <option value="Unbounded">Unbounded</option>
                            <option value="TickBudget">Tick budget</option>
                        </select>
                    </label>
                    {form.durationPolicy === "TickBudget" && (
                        <label className="agb-field">
                            <span>Tick budget</span>
                            <input className="form-control" type="number" name="TickBudget" required min={1} step={1}
                                value={form.tickBudget} disabled={published}
                                onChange={(e) => Patch({ tickBudget: e.target.value })} placeholder="1200" />
                            <InvalidFeedback>A tick-budgeted game needs a budget of at least one tick.</InvalidFeedback>
                            {fieldErrors("TickBudget")}
                        </label>
                    )}

                    {form.seedPolicy === "Fixed" && (
                        // Optional to SAVE (drafts may still be taking shape) but required to
                        // publish — the server rejects a fixed-seed publish without it.
                        <label className="agb-field">
                            <span>Sim start (pins timestamps)</span>
                            <input className="form-control" type="datetime-local" name="SimStartTime"
                                value={form.simStartTime} disabled={published}
                                onChange={(e) => Patch({ simStartTime: e.target.value })} />
                            {fieldErrors("SimStart")}
                        </label>
                    )}
                </div>
                {form.seedPolicy === "Fixed" && (
                    <p className="ml-hint mt-1">A fixed-seed game needs a sim start and a tick budget before it can be published.</p>
                )}
            </section>

            {/* --- News delivery --- */}
            <section className="agb-section">
                <h6 className="ml-section-title">News delivery</h6>
                <div className="agb-policy-grid">
                    <label className="agb-field">
                        <span>Mode</span>
                        <select className="form-select" name="NewsMode" value={form.newsMode} disabled={published}
                            onChange={(e) => Patch({ newsMode: e.target.value as NewsMode })}>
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
                                onChange={(e) => Patch({ newsSpawnIntervalTicks: e.target.value })}
                                placeholder="120 (classic)" />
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

            {/* --- Asset pool --- */}
            <section className="agb-section">
                <h6 className="ml-section-title">Asset pool</h6>
                <AssetPoolBoard value={form.universeSymbols} onChange={(codes) => Patch({ universeSymbols: codes })} />
                {/* The board can't express an invalid pool (it only offers known symbols), so the
                    universe rules are enforced server-side and surfaced here. */}
                {fieldErrors("Universe")}
            </section>

            {/* --- Backplate (cover art) --- */}
            <section className="agb-section">
                <h6 className="ml-section-title">Backplate</h6>
                <div className="d-flex gap-3 align-items-start flex-wrap">
                    {backplateRef
                        ? <img className="agb-backplate-preview" src={BackplateUrl(backplateRef)} alt="Backplate preview" />
                        : <div className="agb-backplate-preview ml-placeholder">no art</div>}
                    <div className="d-flex flex-column gap-2">
                        <label className="ml-btn-outline agb-backplate-pick">
                            {busy === "backplate" ? "Uploading…" : backplateRef ? "Replace image" : "Choose image"}
                            <input type="file" accept="image/png,image/jpeg,image/webp" hidden
                                disabled={busy !== null || !savedId}
                                onChange={(e) => {
                                    void HandleBackplatePicked(e.target.files?.[0]);
                                    e.target.value = ""; // re-picking the same file must re-fire
                                }} />
                        </label>
                        {backplateRef && (
                            <button type="button" className="ml-btn-outline" disabled={busy !== null}
                                onClick={HandleBackplateCleared}>Remove</button>
                        )}
                        <span className="ml-hint">
                            {savedId
                                ? "PNG, JPEG or WebP, up to 2 MB. Cosmetic only — never part of the scenario fingerprint."
                                : "Save a draft first, then add cover art."}
                        </span>
                    </div>
                </div>
            </section>

            {/* --- Actions + preview --- */}
            <section className="agb-section">
                <div className="d-flex gap-2 flex-wrap">
                    <button type="submit" className="ml-btn-cta" disabled={busy !== null}>
                        {busy === "save" ? "Saving…" : savedId ? "Save changes" : "Save draft"}
                    </button>
                    <button type="button" className="ml-btn-outline" onClick={Preview} disabled={busy !== null || !savedId}>
                        {busy === "preview" ? "Running…" : "Preview scenario"}
                    </button>
                    <button type="button" className="ml-btn-outline" onClick={Publish} disabled={busy !== null || !savedId}>
                        {busy === "publish" ? "Publishing…" : "Publish"}
                    </button>
                    {!savedId && <span className="ml-hint align-self-center">Save a draft to preview or publish.</span>}
                </div>

                {fingerprint && <FingerprintPanel fingerprint={fingerprint} />}
            </section>
        </ValidationForm>
    );
}

// The dry-run / publish result: the baseline digest (the fairness proof) and the opening tape —
// "this is the exact market players will face."
function FingerprintPanel({ fingerprint }: { fingerprint: ScenarioFingerprint }) {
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
