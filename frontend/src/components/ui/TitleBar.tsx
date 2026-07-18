
import './TitleBar.css'
import {Button} from "react-bootstrap";
import {Link, useNavigate} from "react-router-dom";
import {useServerConnection} from "@/hooks/useServerConnection.ts";
import { useAuth } from "@/components/layout/Auth/AuthProvider.tsx";
import { Authorized } from "@/components/layout/Auth/Authorized.tsx";

export function TitleBar(){
    const serverConnection = useServerConnection();
    const {status, logout} = useAuth();
    const navigate = useNavigate();

    function handleLogout() {
        logout();
        navigate("/");
    }

    return (
        <div className="title-bar ml-topbar">
            <span className="title-bar-left d-flex align-items-center gap-2">
                <Link to="/" className="text-decoration-none d-flex align-items-center gap-2">
                    <span className="ml-logo-mark">M</span>
                    <span className="ml-brand">MarketLab</span>
                </Link>
            </span>
            <span className="title-bar-center" />
            <span className="title-bar-right d-flex align-items-center justify-content-end gap-3">
                {import.meta.env.DEV && <AccessTokenDebugBadge />}
                <ServerConnectionPill status={serverConnection} />
                <Authorized roles={["Admin"]}>
                    <Link to="/admin/game-types">
                        <Button className="ml-btn-outline" variant="light"> Game-types </Button>
                    </Link>
                </Authorized>
                {status === "authed"
                    ? <Button className="ml-btn-outline" variant="light" onClick={handleLogout}>Logout</Button>
                    : <Link to="/login">
                        <Button className="ml-btn-outline" variant="light"> Login </Button>
                      </Link>}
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
