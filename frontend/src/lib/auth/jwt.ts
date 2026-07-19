// Minimal client-side JWT reading — just enough to gate admin-only UI. This is NOT a security
// boundary (the server re-checks [Authorize(Roles="Admin")] on every write); it only decides
// what to render so a non-admin isn't shown controls that would 403 anyway.

// The role claim the API emits (ClaimTypes.Role) surfaces in the token under the short "role"
// key; older tokens or different handlers may use the full WS-* schema URI, so we read both.
const ROLE_CLAIM_KEYS = ["role", "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"];

type JwtPayload = Record<string, unknown>;

function decodeJwt(token: string): JwtPayload | null {
    const _Parts = token.split(".");
    if (_Parts.length !== 3) return null;

    try {
        // base64url -> base64, then decode the UTF-8 JSON payload.
        const _Base64 = _Parts[1].replace(/-/g, "+").replace(/_/g, "/");
        const _Json = decodeURIComponent(
            atob(_Base64)
                .split("")
                .map((char) => "%" + ("00" + char.charCodeAt(0).toString(16)).slice(-2))
                .join(""),
        );
        return JSON.parse(_Json) as JwtPayload;
    } catch {
        return null;
    }
}

// The role claims on the token. Callers don't test roles directly — they go through
// AuthProvider's hasRoles (and the <Authorized> / <RequireRoles> wrappers over it).
export function rolesFromToken(token: string | null): string[] {
    if (!token) return [];

    const _Payload = decodeJwt(token);
    if (!_Payload) return [];

    for (const _Key of ROLE_CLAIM_KEYS) {
        const _Value = _Payload[_Key];
        if (typeof _Value === "string") return [_Value];
        if (Array.isArray(_Value)) return _Value.filter((role): role is string => typeof role === "string");
    }

    return [];
}

// The user's stable id claim (JwtClaimTypes.Uid on the server). UI-only — never sent as proof of identity.
export function userIdFromToken(token: string | null): string | null {
    if (!token) return null;

    const _Payload = decodeJwt(token);
    const _Uid = _Payload?.uid;
    return typeof _Uid === "string" ? _Uid : null;
}

// True when the access token is missing, unreadable, or within skewMs of expiry.
export function isAccessTokenExpired(token: string | null, skewMs = 30_000): boolean {
    if (!token) return true;

    const payload = decodeJwt(token);
    if (!payload || typeof payload.exp !== "number") return true;

    return Date.now() >= payload.exp * 1000 - skewMs;
}
