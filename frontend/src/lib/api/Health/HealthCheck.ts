import {type ApiResult, MarketSimApiFetch} from "@/lib/api/MarketSimApiAccess.ts";
import type {HealthResponse} from "@/types/Health/HealthResponse.ts";
import {MarketSimBaseUri} from "@/lib/utils/UriBuilder.ts";

export async function CheckHealth() : Promise<ApiResult<HealthResponse>>{
    return MarketSimApiFetch<null, HealthResponse>(MarketSimBaseUri("health"), "GET", null);
}
