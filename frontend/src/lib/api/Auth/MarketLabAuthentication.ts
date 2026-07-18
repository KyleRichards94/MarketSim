import { type ApiResult, MarketSimApiFetch } from "@/lib/api/MarketSimApiAccess.ts";
import type { LoginResponse } from "@/types/Login/LoginResponse.ts";
import type { LoginRequest } from "@/types/Login/LoginRequest.ts";
import type { RefreshRefreshTokenRequest } from "@/types/RefreshRefreshToken/RefreshRefreshTokenRequest.ts";
import type { RefreshRefreshTokenResponse } from "@/types/RefreshRefreshToken/RefreshRefreshTokenResponse.ts";
import { MarketSimBaseUri } from "@/lib/utils/UriBuilder.ts";

export async function Login(credentials: LoginRequest): Promise<ApiResult<LoginResponse>> {
   return MarketSimApiFetch<LoginRequest, LoginResponse>(MarketSimBaseUri("auth/login"), "POST", credentials);
}

//TODO revire Refresh Token flow
export async function RefreshRefreshToken(request: RefreshRefreshTokenRequest): Promise<ApiResult<RefreshRefreshTokenResponse>> {

   const accessToken = localStorage.getItem("accessToken");

   const response = await fetch(MarketSimBaseUri("auth/refresh"), {
      method: "POST",
      headers: {
         'Content-Type': 'application/json',
         ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
      },
      body: request ? JSON.stringify(request) : null,
   });

   if (!response.ok) {
      return {
         ok: false,
         error: await response.json()
      };
   }

   return {
      ok: true,
      data: await response.json()
   };
}

