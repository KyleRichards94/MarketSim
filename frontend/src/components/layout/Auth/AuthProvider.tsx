import {createContext, useCallback, useContext, useEffect, useMemo, useState} from 'react';
import {Login} from "@/lib/api/Auth/MarketLabAuthentication.ts";
import type {ApiResult} from "@/lib/api/MarketSimApiAccess.ts";
import type {LoginRequest} from "@/types/Login/LoginRequest.ts";
import type {LoginResponse} from "@/types/Login/LoginResponse.ts";
import {rolesFromToken} from "@/lib/auth/jwt.ts";

type AuthStatus = 'loading' | 'authed' | 'anon';

// How a required-roles list is satisfied: "any" (at least one) or "all" (every one).
export type RoleMatch = 'any' | 'all';

type AuthContextValue = {
    status: AuthStatus;
    accessToken: string | null;
    // The role claims carried by the current token.
    roles: string[];
    // The single place role checks are decided. Components declare what they need
    // (<Authorized roles={[...]}/>, <RequireRoles roles={[...]}/>) instead of reading
    // individual flags — no per-role booleans on the context. An empty list = no requirement.
    hasRoles: (required: string[], match?: RoleMatch) => boolean;
    login: (credentials: LoginRequest) => Promise<ApiResult<LoginResponse>>;
    logout: () => void;
};

const AuthContext = createContext<AuthContextValue | null>(null);
export const useAuth = () => useContext(AuthContext)!;

//TODO hookup refresh tokens
export function AuthProvider({ children }: { children: React.ReactNode }) {
    const [status, setStatus] = useState<AuthStatus>('loading');
    const [accessToken, setAccessToken] = useState<string | null>(null);

    useEffect(() => {
        const storedAccessToken = localStorage.getItem("accessToken");
        setAccessToken(storedAccessToken);
        setStatus(storedAccessToken ? 'authed' : 'anon');
    }, []);

    const roles = useMemo(() => rolesFromToken(accessToken), [accessToken]);

    const hasRoles = useCallback(
        (required: string[], match: RoleMatch = 'any') => {
            if (required.length === 0) return true;

            return match === 'all'
                ? required.every((role) => roles.includes(role))
                : required.some((role) => roles.includes(role));
        },
        [roles],
    );

    async function login(credentials: LoginRequest): Promise<ApiResult<LoginResponse>> {
        const response = await Login(credentials);

        if (response.ok) {
            localStorage.setItem("accessToken", response.data.accessToken);
            localStorage.setItem("RefreshToken", response.data.refreshToken);
            setAccessToken(response.data.accessToken);
            setStatus('authed');
        }

        return response;
    }

    function logout() {
        localStorage.removeItem("accessToken");
        localStorage.removeItem("RefreshToken");
        setAccessToken(null);
        setStatus('anon');
    }

    return (
        <AuthContext.Provider value={{ status, accessToken, roles, hasRoles, login, logout }}>
            {children}
        </AuthContext.Provider>
    );
}
