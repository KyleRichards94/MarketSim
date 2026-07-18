// Server-side validation messages for one field. The API returns FluentValidation failures as a
// flat string[] (ProblemDetails "errors"), so each field renders the subset that mentions it —
// e.g. filter={message => message.includes("Name")}. Client-side rules stay on the inputs
// themselves via native validity + <InvalidFeedback>; this is the server's half of the story.
export function ListErrors(props: { errors: string[]; filter: (item: string) => boolean }) {
    return (
        <>
            {props.errors.filter(props.filter).map((error) => (
                <li key={error} className="small form-label text-danger">
                    {error}
                </li>
            ))}
        </>
    );
}
