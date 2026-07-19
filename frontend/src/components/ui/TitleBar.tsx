
import './TitleBar.css'
import {Link} from "react-router-dom";
import {useServerConnection} from "@/hooks/useServerConnection.ts";
import { useAuth } from "@/components/layout/Auth/AuthProvider.tsx";
import { useSidebar } from "@/components/layout/Sidebar/SidebarContext.tsx";

export function TitleBar(){
    const serverConnection = useServerConnection();
    const { toggle, collapsed } = useSidebar();

    return (
        <div className="title-bar ml-topbar">
            <span className="title-bar-left d-flex align-items-center gap-2">
                <button
                    type="button"
                    className={`hamburger-container${collapsed ? " collapsed" : ""}`}
                    onClick={toggle}
                    aria-label={collapsed ? "Expand sidebar" : "Collapse sidebar"}
                    aria-expanded={!collapsed}
                    aria-controls="app-sidebar"
                >
                    <span className="hamburger-handle hamburger-top" />
                    <span className="hamburger-handle hamburger-middle" />
                    <span className="hamburger-handle hamburger-bottom" />
                </button>
                <Link to="/" className="text-decoration-none d-flex align-items-center">
                    <span className="ml-brand">MarketLab</span>
                </Link>
            </span>
            <span className="title-bar-center" />
            <span className="title-bar-right d-flex align-items-center justify-content-end gap-3">
                {import.meta.env.DEV && <AccessTokenDebugBadge />}
                <ServerConnectionPill status={serverConnection} />
            </span>
        </div>
    )
}

export function ServerConnectionPill({ status }: { status: ReturnType<typeof useServerConnection> }){
    return (
        <span className="ml-chip" title={_ServerConnectionLabels[status]}>
            <span className={`server-connection-dot server-connection-dot-${status}`} />
            {status === "connected" ? "Session live" : status === "checking" ? "Connecting…" : "Offline"}
        </span>
    )
}

function AccessTokenDebugBadge(){
    const {status, accessToken} = useAuth();

    const tokenPreview = accessToken ? `${accessToken.slice(0, 10)}...` : "none";

    return (
        <span className="access-token-debug-badge" title={accessToken ?? "no access token"}>
            [{status}] {tokenPreview}
        </span>
    )
}

const _ServerConnectionLabels: Record<ReturnType<typeof useServerConnection>, string> = {
    checking: "Connecting to server...",
    connected: "Connected to server",
    disconnected: "Server unreachable",
};
