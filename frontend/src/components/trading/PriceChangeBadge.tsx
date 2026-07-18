export function priceChangePct(current: number, windowStart: number | undefined): number | null {
    if (windowStart === undefined) return null;
    return ((current - windowStart) / windowStart) * 100;
}

export function PriceChangeBadge({changePct, decimals = 1, className = ""}: {
    changePct: number | null;
    decimals?: number;
    className?: string;
}) {
    if (changePct === null) return null;

    const isUp = changePct >= 0;
    return (
        <span className={`ml-change ${isUp ? "up" : "down"}${className ? ` ${className}` : ""}`}>
            {isUp ? "▲" : "▼"} {Math.abs(changePct).toFixed(decimals)}%
        </span>
    );
}
