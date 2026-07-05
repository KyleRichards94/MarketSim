import {type ApiResult, MarketSimApiFetch} from "@/lib/api/MarketSimApiAccess.ts";
import type { LoginResponse } from "@/types/Login/LoginResponse.ts";
import type { LoginRequest } from "@/types/Login/LoginRequest.ts";
import type { RefreshRefreshTokenRequest} from "@/types/RefreshRefreshToken/RefreshRefreshTokenRequest.ts";
import type {RefreshRefreshTokenResponse} from "@/types/RefreshRefreshToken/RefreshRefreshTokenResponse.ts";
import { MarketSimBaseUri} from "@/lib/utils/UriBuilder.ts";

export async function Login(credentials:LoginRequest) : Promise<ApiResult<LoginResponse>>{
   return  MarketSimApiFetch<LoginRequest, LoginResponse>(MarketSimBaseUri("auth/login"), "POST", credentials);
}

export async function RefreshRefreshToken(request:RefreshRefreshTokenRequest) : Promise<ApiResult<RefreshRefreshTokenResponse>>{
   return  MarketSimApiFetch<RefreshRefreshTokenRequest, RefreshRefreshTokenResponse>(MarketSimBaseUri("auth/refresh"), "POST", request);
}

