// Unfiltered error list for surfaces that show every message (session join, stream failures).
export function ErrorList({errors}: { errors: string[] }) {
    if (errors.length === 0) return null;

    return (
        <ul className="list-unstyled mb-0">
            {errors.map(error => (
                <li key={error} className="small form-label text-danger">
                    {error}
                </li>
            ))}
        </ul>
    );
}
