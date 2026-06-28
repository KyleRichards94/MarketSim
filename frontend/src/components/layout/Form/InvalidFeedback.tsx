import type {ReactNode} from "react";

export function InvalidFeedback(props: {children: ReactNode}) {

    return (
        <>
            <div className="invalid-feedback">
                {props.children}
            </div>
        </>
    )
}