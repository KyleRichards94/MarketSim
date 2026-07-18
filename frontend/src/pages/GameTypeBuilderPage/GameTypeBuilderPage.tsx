import { useEffect, useMemo, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { AssetPoolBoard } from "@/components/admin/AssetPoolBoard.tsx";
import {
    CreateDefinition,
    GetDefinitions,
    PreviewDefinition,
    PublishDefinition,
    UpdateDefinition,
} from "@/lib/api/GameTypes/GameTypesApi.ts";
import type { UpsertSessionDefinitionRequest } from "@/types/GameTypes/UpsertSessionDefinitionRequest.ts";
import type { DurationPolicy, SeedPolicy, TickRatePolicy } from "@/types/GameTypes/SessionDefinition.ts";
import type { ScenarioFingerprint } from "@/types/GameTypes/ScenarioFingerprint.ts";
import type { ErrorResponse } from "@/lib/api/MarketSimApiAccess.ts";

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
};

export function GameTypeBuilderPage() {
    const { id: routeId } = useParams();
    const navigate = useNavigate();

    const [form, setForm] = useState<FormState>(BLANK);
    const [savedId, setSavedId] = useState<string | null>(routeId ?? null);
    const [published, setPublished] = useState(false);
    const [loading, setLoading] = useState<boolean>(Boolean(routeId));
    const [busy, setBusy] = useState<string | null>(null);
    const [error, setError] = useState<string | null>(null);
    const [fingerprint, setFingerprint] = useState<ScenarioFingerprint | null>(null);

    // Edit mode: hydrate the form from the existing definition (read off the public catalogue).
    useEffect(() => {
        if (!routeId) return;
        let _Cancelled = false;

        GetDefinitions().then((result) => {
            if (_Cancelled) return;
            if (result.ok) {
                const _Definition = result.data.definitions.find((definition) => definition.id === routeId);
                if (_Definition) {
                    setForm({
                        name: _Definition.name,
                        description: _Definition.description,
                        seedPolicy: _Definition.seedPolicy as SeedPolicy,
                        fixedSeed: "",
                        simSpanPerTickSeconds: _Definition.simSpanPerTickSeconds,
                        tickRatePolicy: _Definition.tickRatePolicy as TickRatePolicy,
                        tickRateMs: _Definition.tickRateMs,
                        durationPolicy: _Definition.durationPolicy as DurationPolicy,
                        tickBudget: _Definition.tickBudget?.toString() ?? "",
                        simStartTime: "",
                        universeSymbols: _Definition.universeSymbols,
                    });
                    setPublished(Boolean(_Definition.baselineDigest));
                } else {
                    setError("That game-type could not be found.");
                }
            } else {
                setError(result.error.detail ?? "Failed to load the game-type.");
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
    }), [form]);

    function Fail(prefix: string, apiError: ErrorResponse) {
        setError(`${prefix}: ${apiError.detail ?? apiError.code ?? "unknown error"}`);
    }

    async function Save() {
        setBusy("save");
        setError(null);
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
        setError(null);
        const _Result = await PreviewDefinition(savedId);
        if (_Result.ok) setFingerprint(_Result.data);
        else Fail("Preview failed", _Result.error);
        setBusy(null);
    }

    async function Publish() {
        if (!savedId) return;
        setBusy("publish");
        setError(null);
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
        //TODO: use Validation Form component to handle form state and validation using InvalidFeedback Component
        <main className="agb-builder p-4">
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
            {error && <div className="ml-ticket-error mt-3">{error}</div>}

            {/* --- Basics --- */}
            <section className="agb-section">
                <h6 className="ml-section-title">Basics</h6>
                <label className="agb-field">
                    <span>Name</span>
                    <input className="form-control" value={form.name} onChange={(e) => Patch({ name: e.target.value })} placeholder="Day Trader Sprint" />
                </label>
                <label className="agb-field">
                    <span>Description</span>
                    <textarea className="form-control" rows={2} value={form.description} onChange={(e) => Patch({ description: e.target.value })} placeholder="What makes this game-type distinct…" />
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
                                <input className="form-control" type="number" value={form.fixedSeed} disabled={published}
                                    onChange={(e) => Patch({ fixedSeed: e.target.value })} placeholder="e.g. 20260118" />
                                <button type="button" className="ml-btn-outline" disabled={published}
                                    onClick={() => Patch({ fixedSeed: String(Math.floor(Math.random() * Number.MAX_SAFE_INTEGER)) })}>🎲</button>
                            </div>
                        </label>
                    )}

                    <label className="agb-field">
                        <span>Horizon — sim seconds / tick</span>
                        <input className="form-control" type="number" min={0.0001} value={form.simSpanPerTickSeconds} disabled={published}
                            onChange={(e) => Patch({ simSpanPerTickSeconds: Number(e.target.value) })} />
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
                        <input className="form-control" type="number" min={25} max={2000} step={25} value={form.tickRateMs}
                            onChange={(e) => Patch({ tickRateMs: Number(e.target.value) })} />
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
                            <input className="form-control" type="number" min={1} value={form.tickBudget} disabled={published}
                                onChange={(e) => Patch({ tickBudget: e.target.value })} placeholder="1200" />
                        </label>
                    )}

                    {form.seedPolicy === "Fixed" && (
                        <label className="agb-field">
                            <span>Sim start (pins timestamps)</span>
                            <input className="form-control" type="datetime-local" value={form.simStartTime} disabled={published}
                                onChange={(e) => Patch({ simStartTime: e.target.value })} />
                        </label>
                    )}
                </div>
                {form.seedPolicy === "Fixed" && (
                    <p className="ml-hint mt-1">A fixed-seed game needs a sim start and a tick budget before it can be published.</p>
                )}
            </section>

            {/* --- Asset pool --- */}
            <section className="agb-section">
                <h6 className="ml-section-title">Asset pool</h6>
                <AssetPoolBoard value={form.universeSymbols} onChange={(codes) => Patch({ universeSymbols: codes })} />
            </section>

            {/* --- Actions + preview --- */}
            <section className="agb-section">
                <div className="d-flex gap-2 flex-wrap">
                    <button type="button" className="ml-btn-cta" onClick={Save} disabled={busy !== null || form.name.trim() === ""}>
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
        </main>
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
