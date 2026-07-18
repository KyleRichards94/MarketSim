import type {ReactNode} from "react";
import {Navigate} from "react-router-dom";
import {useAuth} from "@/components/layout/Auth/AuthProvider.tsx";

// Route guard for admin-only pages. Anonymous users are sent to login; authenticated non-admins
// get a plain "not authorised" notice rather than the builder. The server enforces the real gate.
export function RequireAdmin({ children }: { children: ReactNode }) {
    const { status, isAdmin } = useAuth();

    if (status === "loading") {
        return <p className="ml-hint p-3">Checking access…</p>;
    }

    if (status === "anon") {
        return <Navigate to="/login" replace />;
    }

    if (!isAdmin) {
        return (
            <main className="p-4">
                <h1 className="ml-brand">Not authorised</h1>
                <p className="ml-hint">The game-type builder is available to administrators only.</p>
            </main>
        );
    }

    return <>{children}</>;
}
