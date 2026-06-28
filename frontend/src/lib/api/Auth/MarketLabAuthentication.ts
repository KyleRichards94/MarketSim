import {type ApiResult, MarketSimApiFetch} from "@/lib/api/MarketSimApiAccess.ts";
import type { LoginResponse } from "@/types/Login/LoginResponse.ts";
import type { LoginRequest } from "@/types/Login/LoginRequest.ts";
import { MarketSimBaseUri} from "@/lib/utils/UriBuilder.ts";

export async function Login(credentials:LoginRequest) : Promise<ApiResult<LoginResponse>>{
   return  MarketSimApiFetch<LoginRequest, LoginResponse>(MarketSimBaseUri("auth/login"), "POST", credentials);
}
