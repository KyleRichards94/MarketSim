import {type ApiResult, MarketSimApiFetch} from "@/lib/api/MarketSimApiAccess.ts";
import type {CreateUsersResponse} from "@/types/Users/CreateUsersResponse.ts";
import type {CreateUserRequest} from "@/types/Users/CreateUserRequest.ts";
import { MarketSimBaseUri} from "@/lib/utils/UriBuilder.ts";

export async function CreateUser(credentials:CreateUserRequest) : Promise<ApiResult<CreateUsersResponse>>
{
    return MarketSimApiFetch<CreateUserRequest, CreateUsersResponse>(MarketSimBaseUri("Users"), "POST", credentials);
}