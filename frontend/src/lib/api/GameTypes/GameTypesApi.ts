import { type ApiResult, MarketSimApiFetch } from "@/lib/api/MarketSimApiAccess.ts";
import { ensureFreshAccessToken, refreshAccessToken } from "@/lib/auth/tokenRefresh.ts";
import { MarketSimBaseUri } from "@/lib/utils/UriBuilder.ts";
import type { GetDefinitionsResponse, SessionDefinitionDetail } from "@/types/GameTypes/SessionDefinition.ts";
import type { UpsertSessionDefinitionRequest } from "@/types/GameTypes/UpsertSessionDefinitionRequest.ts";
import type { ScenarioFingerprint } from "@/types/GameTypes/ScenarioFingerprint.ts";
import type { LeaderboardResponse } from "@/types/GameTypes/Leaderboard.ts";

// The game-type catalogue is read from the public sessions endpoint (players list game-types to
// play); the write/publish surface is the admin-gated sessiondefinitions controller.

export function GetDefinitions(): Promise<ApiResult<GetDefinitionsResponse>> {
    return MarketSimApiFetch<null, GetDefinitionsResponse>(MarketSimBaseUri("sessions/definitions"), "GET", null);
}

export function GetLeaderboard(definitionId: string): Promise<ApiResult<LeaderboardResponse>> {
    return MarketSimApiFetch<null, LeaderboardResponse>(
        MarketSimBaseUri(`sessions/definitions/${definitionId}/leaderboard`), "GET", null);
}

// Admin read of a single definition (includes fixedSeed / simStartTime) — the builder hydrates
// from this rather than the public catalogue so an edit round-trips faithfully.
export function GetDefinition(id: string): Promise<ApiResult<SessionDefinitionDetail>> {
    return MarketSimApiFetch<null, SessionDefinitionDetail>(MarketSimBaseUri(`sessiondefinitions/${id}`), "GET", null);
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

// The served URL for a stored backplate ref (anonymous endpoint — lobby cards render pre-login).
export function BackplateUrl(imageRef: string): string {
    return MarketSimBaseUri(`sessiondefinitions/backplates/${imageRef}`);
}

// Multipart upload — hand-rolled rather than MarketSimApiFetch, which is JSON-only. The browser
// sets the multipart boundary itself, so Content-Type is deliberately NOT set here.
export async function UploadBackplate(id: string, file: File): Promise<ApiResult<string>> {
    let accessToken = await ensureFreshAccessToken();
    const body = new FormData();
    body.append("image", file);

    let response = await fetch(MarketSimBaseUri(`sessiondefinitions/${id}/backplate`), {
        method: "POST",
        headers: accessToken ? { Authorization: `Bearer ${accessToken}` } : {},
        body,
    });

    if (response.status === 401) {
        accessToken = await refreshAccessToken();
        if (accessToken) {
            response = await fetch(MarketSimBaseUri(`sessiondefinitions/${id}/backplate`), {
                method: "POST",
                headers: { Authorization: `Bearer ${accessToken}` },
                body,
            });
        }
    }

    if (!response.ok) {
        return { ok: false, error: await response.json() };
    }
    return { ok: true, data: await response.text() };
}

export function ClearBackplate(id: string): Promise<ApiResult<void>> {
    return MarketSimApiFetch<null, void>(MarketSimBaseUri(`sessiondefinitions/${id}/backplate`), "DELETE", null);
}
