import type {ReactNode} from "react";
import {useAuth, type RoleMatch} from "@/components/layout/Auth/AuthProvider.tsx";

// Declarative gate for a PIECE OF UI (nav links, buttons, panels): renders its children only when
// the signed-in user carries the required role claims, otherwise the fallback (nothing by default).
// Callers declare what a control needs — <Authorized roles={["Admin"]}> — instead of reaching for
// per-role booleans and inline && checks, so the check itself lives in one place (AuthProvider).
//
// This is presentation only. The server re-checks [Authorize(Roles=...)] on every request; hiding
// a control is a UX affordance, never the security boundary. For whole routes use RequireRoles,
// which redirects/explains rather than silently rendering nothing.
export function Authorized({ roles, match = "any", fallback = null, children }: {
    roles: string[];
    match?: RoleMatch;
    fallback?: ReactNode;
    children: ReactNode;
}) {
    const { hasRoles } = useAuth();

    return <>{hasRoles(roles, match) ? children : fallback}</>;
}
