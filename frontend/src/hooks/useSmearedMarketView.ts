import {useMemo} from "react";
import type {SessionHistoryCache} from "@/lib/market/PriceHistoryCache.ts";
import {SmearedMarketView} from "@/lib/market/SmearedMarketView.ts";
import {useSessionSmear} from "@/hooks/useSessionSmear.ts";
import type {SessionTick} from "@/types/Sessions/MarketTick.ts";

// One hook for live presentation data: the raw history cache plus the smear layer that walks
// each frame's prints across wall-clock time. Returns a facade whose methods always apply
// smear overlays — consumers never touch SmearChartOverlay directly.
export function useSmearedMarketView(frame: SessionTick | null, history: SessionHistoryCache): SmearedMarketView {
    const smear = useSessionSmear(frame, history);
    return useMemo(() => new SmearedMarketView(history, smear), [history, smear]);
}
