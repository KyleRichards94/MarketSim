import {RefreshRefreshToken} from "@/lib/api/Auth/MarketLabAuthentication.ts";
import {isAccessTokenExpired} from "@/lib/auth/jwt.ts";

type AccessTokenListener = (accessToken: string | null) => void;

const listeners = new Set<AccessTokenListener>();

export function subscribeAccessToken(listener: AccessTokenListener): () => void {
    listeners.add(listener);
    return () => listeners.delete(listener);
}

function notifyListeners(accessToken: string | null) {
    for (const listener of listeners)
        listener(accessToken);
}

export function readStoredAccessToken(): string | null {
    return localStorage.getItem("accessToken");
}

export function storeAuthTokens(accessToken: string, refreshToken: string) {
    localStorage.setItem("accessToken", accessToken);
    localStorage.setItem("refreshToken", refreshToken);
    notifyListeners(accessToken);
}

export function clearAuthTokens() {
    localStorage.removeItem("accessToken");
    localStorage.removeItem("refreshToken");
    notifyListeners(null);
}

let refreshInFlight: Promise<string | null> | null = null;

// Exchange the refresh token for a new pair. Collapses concurrent callers into one request.
export async function refreshAccessToken(): Promise<string | null> {
    if (refreshInFlight)
        return refreshInFlight;

    refreshInFlight = (async () => {
        const refreshToken = localStorage.getItem("refreshToken");
        if (!refreshToken) {
            clearAuthTokens();
            return null;
        }

        const response = await RefreshRefreshToken({refreshToken});
        if (!response.ok) {
            clearAuthTokens();
            return null;
        }

        storeAuthTokens(response.data.accessToken, response.data.refreshToken);
        return response.data.accessToken;
    })();

    try {
        return await refreshInFlight;
    } finally {
        refreshInFlight = null;
    }
}

// Returns a still-valid access token, refreshing first when needed.
export async function ensureFreshAccessToken(): Promise<string | null> {
    const accessToken = readStoredAccessToken();
    if (accessToken && !isAccessTokenExpired(accessToken))
        return accessToken;

    return refreshAccessToken();
}
