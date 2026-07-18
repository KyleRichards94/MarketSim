import {AssetPoolBoard} from "@/components/admin/AssetPoolBoard.tsx";
import {BackplateUrl} from "@/lib/api/GameTypes/GameTypesApi.ts";
import type {BuilderFieldKey} from "@/pages/GameTypeBuilderPage/builderFieldErrors.tsx";
import type {FormState} from "@/pages/GameTypeBuilderPage/formState.ts";
import type {ReactNode} from "react";

type AssetPoolSectionProps = {
    form: FormState;
    patch: (patch: Partial<FormState>) => void;
    fieldErrors: (field: BuilderFieldKey) => ReactNode;
};

export function BuilderAssetPoolSection({form, patch, fieldErrors}: AssetPoolSectionProps) {
    return (
        <section className="agb-section">
            <h6 className="ml-section-title">Asset pool</h6>
            <AssetPoolBoard value={form.universeSymbols} onChange={(codes) => patch({universeSymbols: codes})}/>
            {fieldErrors("Universe")}
        </section>
    );
}

type BackplateSectionProps = {
    savedId: string | null;
    backplateRef: string | null;
    busy: boolean;
    onPick: (file: File | undefined) => void;
    onClear: () => void;
};

export function BuilderBackplateSection({savedId, backplateRef, busy, onPick, onClear}: BackplateSectionProps) {
    return (
        <section className="agb-section">
            <h6 className="ml-section-title">Backplate</h6>
            <div className="d-flex gap-3 align-items-start flex-wrap">
                {backplateRef
                    ? <img className="agb-backplate-preview" src={BackplateUrl(backplateRef)} alt="Backplate preview"/>
                    : <div className="agb-backplate-preview ml-placeholder">no art</div>}
                <div className="d-flex flex-column gap-2">
                    <label className="ml-btn-outline agb-backplate-pick">
                        {busy ? "Uploading…" : backplateRef ? "Replace image" : "Choose image"}
                        <input type="file" accept="image/png,image/jpeg,image/webp" hidden
                            disabled={busy || !savedId}
                            onChange={(e) => {
                                onPick(e.target.files?.[0]);
                                e.target.value = "";
                            }}/>
                    </label>
                    {backplateRef && (
                        <button type="button" className="ml-btn-outline" disabled={busy} onClick={onClear}>Remove</button>
                    )}
                    <span className="ml-hint">
                        {savedId
                            ? "PNG, JPEG or WebP, up to 2 MB. Cosmetic only — never part of the scenario fingerprint."
                            : "Save a draft first, then add cover art."}
                    </span>
                </div>
            </div>
        </section>
    );
}
