// A generic segmented pill control in the MarketLab style (see theme.css .ml-pills). One
// component serves every exclusive-choice toggle — chart mode, timeframe — so the pill markup
// and active-state handling live in exactly one place.

export interface PillOption<TValue extends string> {
    value: TValue;
    label: string;
}

interface PillGroupProps<TValue extends string> {
    options: ReadonlyArray<PillOption<TValue>>;
    value: TValue;
    onChange: (value: TValue) => void;
    ariaLabel: string;
}

export function PillGroup<TValue extends string>({options, value, onChange, ariaLabel}: PillGroupProps<TValue>) {
    return (
        <div className="ml-pills" role="group" aria-label={ariaLabel}>
            {options.map(option => (
                <button key={option.value} type="button"
                        className={`ml-pill ${option.value === value ? "active" : ""}`}
                        onClick={() => onChange(option.value)}>
                    {option.label}
                </button>
            ))}
        </div>
    );
}
