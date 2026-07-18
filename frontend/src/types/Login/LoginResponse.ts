// Expiry fields arrive as ISO strings from JSON — not parsed Date instances.
export type LoginResponse = {
    accessToken: string;
    accessTokenExpiresAt: string;
    refreshToken: string;
    refreshTokenExpiresAt: string;
};