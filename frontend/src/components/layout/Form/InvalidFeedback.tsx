import type {ReactNode} from "react";

export function InvalidFeedback({children}: {children: ReactNode}) {
    return (
        <div className="invalid-feedback">
            {children}
        </div>
    );
}