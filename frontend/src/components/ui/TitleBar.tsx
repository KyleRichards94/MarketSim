
// title bar component
import './TitleBar.css'
import {Button} from "react-bootstrap";
import {useServerConnection} from "@/hooks/useServerConnection.ts";
import { useAuth } from "@/components/layout/Auth/AuthProvider.tsx";

export function TitleBar(){
    const _ServerConnection = useServerConnection();

    return (
        <>
            <div className="title-bar bg-dark text-light">
                <span className="title-bar-left">
                    <Hamburger />
                </span>
                <span className="title-bar-center">
                    Market Sim
                </span>
                <span className="title-bar-right d-flex align-items-center justify-content-end gap-3">
                    <AccessTokenDebugBadge />
                    <ServerConnectionIndicator status={_ServerConnection} />
                     <a href={"/login"}>
                    <Button className="border-light" variant="dark"> Login </Button>
                    </a>
                </span>
            </div>
        </>
    )
}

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

export function ServerConnectionIndicator({ status }: { status: ReturnType<typeof useServerConnection> }){
    return (
        <span className="server-connection-indicator" title={_ServerConnectionLabels[status]}>
            <span className={`server-connection-dot server-connection-dot-${status}`} />
        </span>
    )
}

export function Hamburger(){
    return (
        <>
            <div className="hamburger-container">
                <span className="hamburger-handle hamburger-top"/>
                <span className="hamburger-handle hamburger-middle"/>
                <span className="hamburger-handle hamburger-bottom"/>
            </div>
        </>
    )
}