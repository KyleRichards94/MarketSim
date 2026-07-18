import {createContext, useContext, useEffect, useState} from 'react';
import {Login} from "@/lib/api/Auth/MarketLabAuthentication.ts";
import type {ApiResult} from "@/lib/api/MarketSimApiAccess.ts";
import type {LoginRequest} from "@/types/Login/LoginRequest.ts";
import type {LoginResponse} from "@/types/Login/LoginResponse.ts";
import {isAdminToken} from "@/lib/auth/jwt.ts";

type AuthStatus = 'loading' | 'authed' | 'anon';

type AuthContextValue = {
    status: AuthStatus;
    accessToken: string | null;
    // Derived from the token's role claim — gates admin-only UI (the server re-checks on write).
    isAdmin: boolean;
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
        <AuthContext.Provider value={{ status, accessToken, isAdmin: isAdminToken(accessToken), login, logout }}>
            {children}
        </AuthContext.Provider>
    );
}
