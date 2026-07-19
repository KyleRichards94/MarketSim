import {type ApiResult, MarketSimApiFetch} from "@/lib/api/MarketSimApiAccess.ts";
import type {StartSessionResponse} from "@/types/Sessions/StartSessionResponse.ts";
import {MarketSimBaseUri} from "@/lib/utils/UriBuilder.ts";

// No definition id = ad-hoc free play; with one, starts a run of that game-type.
export async function StartSession(definitionId?: string) : Promise<ApiResult<StartSessionResponse>> {
    return MarketSimApiFetch<{definitionId: string} | null, StartSessionResponse>(
        MarketSimBaseUri("sessions"), "POST", definitionId ? {definitionId} : null);
}
