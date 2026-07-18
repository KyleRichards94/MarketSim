export async function MarketSimApiFetch<TBody, TResponse>(endpoint: string, method: string, body: TBody): Promise<ApiResult<TResponse>> {
    const accessToken = localStorage.getItem("accessToken");

    const response = await fetch(endpoint,
        {
            method: method,
            headers: {
                'Content-Type': 'application/json',
                ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
            },
            body: body ? JSON.stringify(body) : null,
        });
    if (!response.ok) {
        return { ok: false, error: await response.json() as ErrorResponse };
    }
    return { ok: true, data: await response.json() as TResponse };
};

export type ApiResult<TResponse> = { ok: true, data: TResponse } | { ok: false, error: ErrorResponse };

export type ErrorResponse = {
    errorType: string,
    code: string,
    detail: string,
    errors: string[]
}