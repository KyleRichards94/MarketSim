// SignalR surfaces HubException text as "An unexpected error occurred... HubException: <msg>".
// Show just the message part.
export function extractHubError(failure: unknown): string {
    const raw = failure instanceof Error ? failure.message : String(failure);
    const marker = "HubException: ";
    const markerIndex = raw.indexOf(marker);
    return markerIndex >= 0 ? raw.slice(markerIndex + marker.length) : raw;
}
