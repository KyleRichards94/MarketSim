import {type ApiResult, MarketSimApiFetch} from "@/lib/api/MarketSimApiAccess.ts";
import type {JoinSessionResponse} from "@/types/Sessions/JoinSessionResponse.ts";
import type {StartSessionResponse} from "@/types/Sessions/StartSessionResponse.ts";
import {MarketSimBaseUri} from "@/lib/utils/UriBuilder.ts";

export async function JoinSession(sessionId: string ) : Promise<ApiResult<JoinSessionResponse>> {
    return MarketSimApiFetch<null, StartSessionResponse>(MarketSimBaseUri("sessions/join/"+sessionId), "POST", null);
}