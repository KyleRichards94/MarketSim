import { ensureFreshAccessToken, refreshAccessToken } from "@/lib/auth/tokenRefresh.ts";

export async function MarketSimApiFetch<TBody, TResponse>(endpoint: string, method: string, body: TBody): Promise<ApiResult<TResponse>> {
    const accessToken = await ensureFreshAccessToken();

    const response = await fetch(endpoint,
        {
            method: method,
            headers: {
                'Content-Type': 'application/json',
                ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
            },
            body: body ? JSON.stringify(body) : null,
        });

    if (response.status === 401) {
        const refreshedToken = await refreshAccessToken();
        if (refreshedToken) {
            return await MarketSimApiFetch<TBody, TResponse>(endpoint, method, body);
        }
    }

    if (!response.ok) {
        let error: ErrorResponse;
        try {
            error = await response.json() as ErrorResponse;
        } catch {
            error = { detail: response.statusText || "Request failed." };
        }
        return { ok: false, error };
    }
    return { ok: true, data: await response.json() as TResponse };
};

export type ApiResult<TResponse> = { ok: true; data: TResponse } | { ok: false; error: ErrorResponse };

// RFC 7807 ProblemDetails from the API (title = machine-readable code, detail = human message).
// FluentValidation failures also include an errors string array in extensions.
export type ErrorResponse = {
    type?: string;
    title?: string;
    status?: number;
    detail?: string;
    instance?: string;
    errors?: string[];
};

/** Display-safe messages for ErrorList and similar UI — never throws on shape mismatch. */
export function apiErrorMessages(error: ErrorResponse | undefined | null): string[] {
    if (!error) return [];
    if (error.errors?.length) return error.errors;
    if (error.detail) return [error.detail];
    if (error.title) return [error.title];
    return ["Something went wrong."];
}

/** Machine-readable error code (ProblemDetails title, e.g. session_definition.not_found). */
export function apiErrorCode(error: ErrorResponse | undefined | null): string | undefined {
    return error?.title;
}

/** @deprecated Use refreshAccessToken from @/lib/auth/tokenRefresh.ts */
export async function TryRefresh(): Promise<boolean> {
    return (await refreshAccessToken()) !== null;
}
