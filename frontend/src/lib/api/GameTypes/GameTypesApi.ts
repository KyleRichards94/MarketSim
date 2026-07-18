import {type ApiResult, MarketSimApiFetch} from "@/lib/api/MarketSimApiAccess.ts";
import {MarketSimBaseUri} from "@/lib/utils/UriBuilder.ts";
import type {GetDefinitionsResponse} from "@/types/GameTypes/SessionDefinition.ts";
import type {UpsertSessionDefinitionRequest} from "@/types/GameTypes/UpsertSessionDefinitionRequest.ts";
import type {ScenarioFingerprint} from "@/types/GameTypes/ScenarioFingerprint.ts";

// The game-type catalogue is read from the public sessions endpoint (players list game-types to
// play); the write/publish surface is the admin-gated sessiondefinitions controller.

export function GetDefinitions(): Promise<ApiResult<GetDefinitionsResponse>> {
    return MarketSimApiFetch<null, GetDefinitionsResponse>(MarketSimBaseUri("sessions/definitions"), "GET", null);
}

export function CreateDefinition(body: UpsertSessionDefinitionRequest): Promise<ApiResult<string>> {
    return MarketSimApiFetch<UpsertSessionDefinitionRequest, string>(MarketSimBaseUri("sessiondefinitions"), "POST", body);
}

export function UpdateDefinition(id: string, body: UpsertSessionDefinitionRequest): Promise<ApiResult<void>> {
    return MarketSimApiFetch<UpsertSessionDefinitionRequest, void>(MarketSimBaseUri(`sessiondefinitions/${id}`), "PUT", body);
}

export function PreviewDefinition(id: string): Promise<ApiResult<ScenarioFingerprint>> {
    return MarketSimApiFetch<null, ScenarioFingerprint>(MarketSimBaseUri(`sessiondefinitions/${id}/preview`), "POST", null);
}

export function PublishDefinition(id: string): Promise<ApiResult<ScenarioFingerprint>> {
    return MarketSimApiFetch<null, ScenarioFingerprint>(MarketSimBaseUri(`sessiondefinitions/${id}/publish`), "POST", null);
}
