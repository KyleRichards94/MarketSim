import {useCallback, useEffect, useMemo, useState} from "react";
import {useLocation, useNavigate, useParams} from "react-router-dom";
import {
    ClearBackplate,
    CreateDefinition,
    GetDefinition,
    PreviewDefinition,
    PublishDefinition,
    UpdateDefinition,
    UploadBackplate,
} from "@/lib/api/GameTypes/GameTypesApi.ts";
import type {UpsertSessionDefinitionRequest} from "@/types/GameTypes/UpsertSessionDefinitionRequest.ts";
import type {ScenarioFingerprint} from "@/types/GameTypes/ScenarioFingerprint.ts";
import type {ErrorResponse} from "@/lib/api/MarketSimApiAccess.ts";
import {ValidationForm} from "@/components/layout/Form/ValidationForm.tsx";
import {BuilderActionsSection} from "@/pages/GameTypeBuilderPage/BuilderActionsSection.tsx";
import {BuilderAssetPoolSection, BuilderBackplateSection} from "@/pages/GameTypeBuilderPage/BuilderAssetPoolSection.tsx";
import {BuilderBasicsSection} from "@/pages/GameTypeBuilderPage/BuilderBasicsSection.tsx";
import {BuilderNewsSection} from "@/pages/GameTypeBuilderPage/BuilderNewsSection.tsx";
import {BuilderPolicySection} from "@/pages/GameTypeBuilderPage/BuilderPolicySection.tsx";
import {builderFieldErrors, type BuilderFieldKey} from "@/pages/GameTypeBuilderPage/builderFieldErrors.tsx";
import {BLANK_FORM, detailToFormState, type FormState} from "@/pages/GameTypeBuilderPage/formState.ts";

type BuilderBusy = "save" | "preview" | "publish" | "backplate" | null;

export function GameTypeBuilderPage() {
    const {id: routeId} = useParams();
    const location = useLocation();
    const navigate = useNavigate();

    const isNew = routeId === "new";
    const savedId = isNew ? null : routeId ?? null;

    const [form, setForm] = useState<FormState>(BLANK_FORM);
    const [published, setPublished] = useState(false);
    const [loading, setLoading] = useState(!isNew && Boolean(routeId));
    const [busy, setBusy] = useState<BuilderBusy>(null);
    const [error, setError] = useState<ErrorResponse | null>(null);
    const [notice, setNotice] = useState<string | null>(null);
    const [fingerprint, setFingerprint] = useState<ScenarioFingerprint | null>(null);
    const [backplateRef, setBackplateRef] = useState<string | null>(null);

    useEffect(() => {
        if (isNew) {
            setForm(BLANK_FORM);
            setPublished(false);
            setBackplateRef(null);
            setFingerprint(null);
            setLoading(false);
            return;
        }

        if (!routeId) return;

        // Create → edit keeps the form the user just saved; skip a round-trip reload.
        if ((location.state as { freshDraft?: boolean } | null)?.freshDraft) {
            setLoading(false);
            navigate(location.pathname, {replace: true, state: null});
            return;
        }

        let cancelled = false;
        setLoading(true);

        GetDefinition(routeId).then((result) => {
            if (cancelled) return;
            if (result.ok) {
                setForm(detailToFormState(result.data));
                setPublished(result.data.isPublished);
                setBackplateRef(result.data.backplateImageRef);
            } else {
                setNotice(result.error.detail ?? "Failed to load the game-type.");
            }
            setLoading(false);
        });

        return () => { cancelled = true; };
    }, [routeId, isNew, location.pathname, location.state, navigate]);

    const patch = useCallback((patchValues: Partial<FormState>) => {
        setForm((previous) => ({...previous, ...patchValues}));
        setFingerprint(null);
    }, []);

    const request: UpsertSessionDefinitionRequest = useMemo(() => ({
        name: form.name.trim(),
        description: form.description.trim(),
        seedPolicy: form.seedPolicy,
        fixedSeed: form.seedPolicy === "Fixed" && form.fixedSeed !== "" ? Number(form.fixedSeed) : null,
        simSpanPerTickSeconds: Number(form.simSpanPerTickSeconds),
        startingCash: Number(form.startingCash),
        maxTradesPerRun: Number(form.maxTradesPerRun),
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
        ticksPerTurn: form.newsMode === "TurnBased" && form.ticksPerTurn !== ""
            ? Number(form.ticksPerTurn)
            : null,
        storiesPerWave: form.newsMode === "TurnBased" && form.storiesPerWave !== ""
            ? Number(form.storiesPerWave)
            : null,
        actionWindowMode: form.newsMode === "TurnBased" ? form.actionWindowMode : null,
        actionWindowSeconds: form.newsMode === "TurnBased" && form.actionWindowMode === "Timed"
            && form.actionWindowSeconds !== ""
            ? Number(form.actionWindowSeconds)
            : null,
    }), [form]);

    const fail = useCallback((prefix: string, apiError: ErrorResponse) => {
        setError(apiError);
        setNotice(`${prefix}: ${apiError.detail ?? apiError.title ?? "unknown error"}`);
    }, []);

    const clearErrors = useCallback(() => {
        setError(null);
        setNotice(null);
    }, []);

    const fieldErrors = useCallback(
        (field: BuilderFieldKey) => builderFieldErrors(error, field),
        [error],
    );

    async function save(submitEvent: React.FormEvent<HTMLFormElement>) {
        if (!submitEvent.currentTarget.checkValidity() || loading) return;

        setBusy("save");
        clearErrors();
        try {
            if (savedId) {
                const result = await UpdateDefinition(savedId, request);
                if (result.ok) {
                    setError(null);
                    setNotice("Changes saved.");
                } else {
                    fail("Save failed", result.error);
                }
            } else {
                const result = await CreateDefinition(request);
                if (result.ok) {
                    setError(null);
                    setNotice("Draft saved.");
                    navigate(`/admin/game-types/${result.data}`, {replace: true, state: {freshDraft: true}});
                } else {
                    fail("Create failed", result.error);
                }
            }
        } finally {
            setBusy(null);
        }
    }

    async function preview() {
        if (!savedId) return;
        setBusy("preview");
        clearErrors();
        const result = await PreviewDefinition(savedId);
        if (result.ok) setFingerprint(result.data);
        else fail("Preview failed", result.error);
        setBusy(null);
    }

    async function handleBackplatePicked(file: File | undefined) {
        if (!file || !savedId) return;
        setBusy("backplate");
        clearErrors();
        const result = await UploadBackplate(savedId, file);
        if (result.ok) setBackplateRef(result.data);
        else fail("Image upload failed", result.error);
        setBusy(null);
    }

    async function handleBackplateCleared() {
        if (!savedId) return;
        setBusy("backplate");
        clearErrors();
        const result = await ClearBackplate(savedId);
        if (result.ok) setBackplateRef(null);
        else fail("Image removal failed", result.error);
        setBusy(null);
    }

    async function publish() {
        if (!savedId) return;
        setBusy("publish");
        clearErrors();
        const result = await PublishDefinition(savedId);
        if (result.ok) {
            setFingerprint(result.data);
            setPublished(result.data.persisted);
        } else {
            fail("Publish failed", result.error);
        }
        setBusy(null);
    }

    if (loading) return <p className="ml-hint p-4">Loading game-type…</p>;

    return (
        <ValidationForm className="agb-builder p-4" onSubmit={save}>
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
            {notice && (
                <div className={error ? "ml-ticket-error mt-3" : "ml-hint mt-3"}>{notice}</div>
            )}

            <BuilderBasicsSection form={form} patch={patch} fieldErrors={fieldErrors}/>
            <BuilderPolicySection form={form} published={published} patch={patch} fieldErrors={fieldErrors}/>
            <BuilderNewsSection form={form} published={published} patch={patch} fieldErrors={fieldErrors}/>
            <BuilderAssetPoolSection form={form} patch={patch} fieldErrors={fieldErrors}/>
            <BuilderBackplateSection
                savedId={savedId}
                backplateRef={backplateRef}
                busy={busy === "backplate"}
                onPick={handleBackplatePicked}
                onClear={handleBackplateCleared}
            />
            <BuilderActionsSection
                savedId={savedId}
                busy={busy}
                loading={loading}
                fingerprint={fingerprint}
                onPreview={preview}
                onPublish={publish}
            />
        </ValidationForm>
    );
}
