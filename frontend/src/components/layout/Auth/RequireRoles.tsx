import type {ReactNode} from "react";
import {Navigate} from "react-router-dom";
import {useAuth, type RoleMatch} from "@/components/layout/Auth/AuthProvider.tsx";

// Route guard for whole pages: anonymous visitors are sent to login, authenticated users missing
// the required roles get a plain "not authorised" notice rather than the page. Takes the required
// claims and resolves them through the same AuthProvider check the rest of the app uses.
//
// The server enforces the real gate; this only decides what the SPA renders. For gating a single
// control inside a page, use <Authorized> instead — it renders nothing rather than redirecting.
export function RequireRoles({ roles, match = "any", children }: {
    roles: string[];
    match?: RoleMatch;
    children: ReactNode;
}) {
    const { status, hasRoles } = useAuth();

    if (status === "loading") {
        return <p className="ml-hint p-3">Checking access…</p>;
    }

    if (status === "anon") {
        return <Navigate to="/login" replace />;
    }

    if (!hasRoles(roles, match)) {
        return (
            <main className="p-4">
                <h1 className="ml-brand">Not authorised</h1>
                <p className="ml-hint">You don’t have access to this area.</p>
            </main>
        );
    }

    return <>{children}</>;
}
