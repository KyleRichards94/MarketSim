import { RefreshRefreshToken } from "./Auth/MarketLabAuthentication";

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
    //TODO revire Refresh Token flow
    if (response.status === 401) {
        const refreshSuccessful = await TryRefresh();
        if (refreshSuccessful) {
            return await MarketSimApiFetch<TBody, TResponse>(endpoint, method, body);
        }
    }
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

export async function TryRefresh(): Promise<boolean> {
    const refreshToken = localStorage.getItem("refreshToken");
    if (!refreshToken)
        return Promise.resolve(false);

    const response = await RefreshRefreshToken({ refreshToken: refreshToken })

    if (response.ok) {
        localStorage.setItem("accessToken", response.data.accessToken);
        localStorage.setItem("refreshToken", response.data.refreshToken);
        console.log("Refreshed access token");
        return true;
    } else {
        localStorage.removeItem("accessToken");
        localStorage.removeItem("refreshToken");
        return false;
    }
}