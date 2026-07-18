
// title bar component
import './TitleBar.css'
import {Button} from "react-bootstrap";
import {useServerConnection} from "@/hooks/useServerConnection.ts";
import { useAuth } from "@/components/layout/Auth/AuthProvider.tsx";

export function TitleBar(){
    const _ServerConnection = useServerConnection();
    // Admin-only chrome; the route itself is also guarded and the server re-checks on write.
    const { isAdmin } = useAuth();

    return (
        <>
            <div className="title-bar ml-topbar">
                <span className="title-bar-left d-flex align-items-center gap-2">
                    <span className="ml-logo-mark">M</span>
                    <span className="ml-brand">MarketLab</span>
                </span>
                <span className="title-bar-center" />
                <span className="title-bar-right d-flex align-items-center justify-content-end gap-3">
                    <AccessTokenDebugBadge />
                    <ServerConnectionPill status={_ServerConnection} />
                    {/* Plain anchor, not a router Link: TitleBar renders outside the RouterProvider. */}
                    {isAdmin && (
                        <a href={"/admin/game-types"}>
                            <Button className="ml-btn-outline" variant="light"> Game-types </Button>
                        </a>
                    )}
                    <a href={"/login"}>
                        <Button className="ml-btn-outline" variant="light"> Login </Button>
                    </a>
                </span>
            </div>
        </>
    )
}

//TODO remove server connection pill
// The mockup's "Session live" style status pill: connection dot + label in a mint chip.
export function ServerConnectionPill({ status }: { status: ReturnType<typeof useServerConnection> }){
    return (
        <span className="ml-chip" title={_ServerConnectionLabels[status]}>
            <span className={`server-connection-dot server-connection-dot-${status}`} />
            {status === "connected" ? "Session live" : status === "checking" ? "Connecting…" : "Offline"}
        </span>
    )
}
//TODO hookup refresh token functionality
export function AccessTokenDebugBadge(){
    const {status, accessToken} = useAuth();

    const _TokenPreview = accessToken ? `${accessToken.slice(0, 10)}...` : "none";

    return (
        <span className="access-token-debug-badge" title={accessToken ?? "no access token"}>
            [{status}] {_TokenPreview}
        </span>
    )
}

const _ServerConnectionLabels: Record<ReturnType<typeof useServerConnection>, string> = {
    checking: "Connecting to server...",
    connected: "Connected to server",
    disconnected: "Server unreachable",
};
