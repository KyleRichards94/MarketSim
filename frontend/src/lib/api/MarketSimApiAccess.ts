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
        return { ok: false, error: await response.json() as ErrorResponse };
    }
    return { ok: true, data: await response.json() as TResponse };
};

export type ApiResult<TResponse> = { ok: true; data: TResponse } | { ok: false; error: ErrorResponse };

export type ErrorResponse = {
    errorType: string,
    code: string,
    detail: string,
    errors: string[]
}

/** @deprecated Use refreshAccessToken from @/lib/auth/tokenRefresh.ts */
export async function TryRefresh(): Promise<boolean> {
    return (await refreshAccessToken()) !== null;
}
