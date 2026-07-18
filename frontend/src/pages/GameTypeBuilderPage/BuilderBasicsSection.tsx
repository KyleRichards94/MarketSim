import {InvalidFeedback} from "@/components/layout/Form/InvalidFeedback.tsx";
import {SESSION_POLICY_BOUNDS} from "@/lib/market/SessionPolicyBounds.ts";
import type {BuilderFieldKey} from "@/pages/GameTypeBuilderPage/builderFieldErrors.tsx";
import type {FormState} from "@/pages/GameTypeBuilderPage/formState.ts";
import type {ReactNode} from "react";

type SectionProps = {
    form: FormState;
    patch: (patch: Partial<FormState>) => void;
    fieldErrors: (field: BuilderFieldKey) => ReactNode;
};

export function BuilderBasicsSection({form, patch, fieldErrors}: SectionProps) {
    return (
        <section className="agb-section">
            <h6 className="ml-section-title">Basics</h6>
            <label className="agb-field">
                <span>Name</span>
                <input className="form-control" name="Name" required maxLength={SESSION_POLICY_BOUNDS.maxNameLength}
                    value={form.name} onChange={(e) => patch({name: e.target.value})} placeholder="Day Trader Sprint"/>
                <InvalidFeedback>Please name the game-type.</InvalidFeedback>
                {fieldErrors("Name")}
            </label>
            <label className="agb-field">
                <span>Description</span>
                <textarea className="form-control" name="Description" rows={2} required maxLength={SESSION_POLICY_BOUNDS.maxDescriptionLength}
                    value={form.description} onChange={(e) => patch({description: e.target.value})} placeholder="What makes this game-type distinct…"/>
                <InvalidFeedback>Please describe what makes this game-type distinct.</InvalidFeedback>
                {fieldErrors("Description")}
            </label>
        </section>
    );
}
