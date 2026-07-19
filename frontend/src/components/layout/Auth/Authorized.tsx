import type {ReactNode} from "react";
import {useAuth, type AuthStatus, type RoleMatch} from "@/components/layout/Auth/AuthProvider.tsx";

// Declarative gate for a PIECE OF UI (nav links, buttons, panels): renders its children only when
// the signed-in user carries the required role claims, otherwise the fallback (nothing by default).
// Callers declare what a control needs — <Authorized roles={["Admin"]}> — instead of reaching for
// per-role booleans and inline && checks, so the check itself lives in one place (AuthProvider).
//
// Optional `auth` gates on login state (`authed` / `anon`) for controls that should only appear
// to signed-in or signed-out visitors. Combine with `roles` when both checks apply.
//
// This is presentation only. The server re-checks [Authorize(Roles=...)] on every request; hiding
// a control is a UX affordance, never the security boundary. For whole routes use RequireRoles,
// which redirects/explains rather than silently rendering nothing.
export function Authorized({ roles, match = "any", auth, fallback = null, children }: {
    roles: string[];
    match?: RoleMatch;
    auth?: Exclude<AuthStatus, "loading">;
    fallback?: ReactNode;
    children: ReactNode;
}) {
    const { status, hasRoles } = useAuth();

    if (auth && status === "loading") {
        return <>{fallback}</>;
    }

    if (auth && status !== auth) {
        return <>{fallback}</>;
    }

    return <>{hasRoles(roles, match) ? children : fallback}</>;
}
