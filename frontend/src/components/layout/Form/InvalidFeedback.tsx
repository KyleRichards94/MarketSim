import type {ReactNode} from "react";

export function InvalidFeedback(props: {children: ReactNode}) {

    return (
        <>
            <li className="small invalid-feedback">
                {props.children}
            </li>
        </>
    )
}