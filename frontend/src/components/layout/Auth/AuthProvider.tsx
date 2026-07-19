import {createContext, useCallback, useContext, useEffect, useMemo, useState} from 'react';
import {Login} from "@/lib/api/Auth/MarketLabAuthentication.ts";
import type {ApiResult} from "@/lib/api/MarketSimApiAccess.ts";
import type {LoginRequest} from "@/types/Login/LoginRequest.ts";
import type {LoginResponse} from "@/types/Login/LoginResponse.ts";
import {rolesFromToken} from "@/lib/auth/jwt.ts";

export type AuthStatus = 'loading' | 'authed' | 'anon';

export type RoleMatch = 'any' | 'all';

type AuthContextValue = {
    status: AuthStatus;
    accessToken: string | null;
    roles: string[];
    hasRoles: (required: string[], match?: RoleMatch) => boolean;
    login: (credentials: LoginRequest) => Promise<ApiResult<LoginResponse>>;
    logout: () => void;
};

const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth(): AuthContextValue {
    const context = useContext(AuthContext);
    if (!context) {
        throw new Error("useAuth must be used within AuthProvider");
    }
    return context;
}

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

    const login = useCallback(async (credentials: LoginRequest): Promise<ApiResult<LoginResponse>> => {
        const response = await Login(credentials);

        if (response.ok) {
            localStorage.setItem("accessToken", response.data.accessToken);
            localStorage.setItem("refreshToken", response.data.refreshToken);
            setAccessToken(response.data.accessToken);
            setStatus('authed');
        }

        return response;
    }, []);

    const logout = useCallback(() => {
        localStorage.removeItem("accessToken");
        localStorage.removeItem("refreshToken");
        setAccessToken(null);
        setStatus('anon');
    }, []);

    const value = useMemo(
        () => ({ status, accessToken, roles, hasRoles, login, logout }),
        [status, accessToken, roles, hasRoles, login, logout],
    );

    return (
        <AuthContext.Provider value={value}>
            {children}
        </AuthContext.Provider>
    );
}
