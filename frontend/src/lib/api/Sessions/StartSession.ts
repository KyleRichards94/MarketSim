import {type ApiResult, MarketSimApiFetch} from "@/lib/api/MarketSimApiAccess.ts";
import type {StartSessionResponse} from "@/types/Sessions/StartSessionResponse.ts";
import {MarketSimBaseUri} from "@/lib/utils/UriBuilder.ts";

export async function StartSession() : Promise<ApiResult<StartSessionResponse>> {
    return MarketSimApiFetch<null, StartSessionResponse>(MarketSimBaseUri("sessions"), "POST", null);
}
