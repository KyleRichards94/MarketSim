import {useMemo} from "react";
import {InstrumentCard} from "@/components/trading/InstrumentCard.tsx";
import type {ChartMode} from "@/components/charts/ChartMode.ts";
import type {SessionHistoryCache} from "@/lib/market/PriceHistoryCache.ts";
import type {SessionSmear} from "@/hooks/useSessionSmear.ts";
import type {MarketTick} from "@/types/Sessions/MarketTick.ts";

// The 4x3 grid: one column per sector, three instruments each.
export function SectorGrid({instruments, history, smear, chartMode, onSelect, columnClass = "col-md-3"}: {
    instruments: MarketTick[];
    history: SessionHistoryCache;
    smear: SessionSmear;
    chartMode: ChartMode;
    onSelect: (symbol: string) => void;
    columnClass?: string;
}) {
    const instrumentsBySector = useMemo(() => {
        const grouped = new Map<string, MarketTick[]>();
        for (const instrument of instruments) {
            const sectorInstruments = grouped.get(instrument.sector);
            if (sectorInstruments)
                sectorInstruments.push(instrument);
            else
                grouped.set(instrument.sector, [instrument]);
        }
        return grouped;
    }, [instruments]);

    return (
        <div className="row g-3">
            {[...instrumentsBySector.entries()].map(([sector, sectorInstruments]) => (
                <div className={columnClass} key={sector}>
                    <h6 className="ml-section-title">{sector}</h6>
                    {sectorInstruments.map(inst => (
                        <InstrumentCard key={inst.symbol} inst={inst} history={history}
                                        smearFrameView={smear.frameViewFor(inst.symbol)}
                                        chartMode={chartMode} onSelect={onSelect}/>
                    ))}
                </div>
            ))}
        </div>
    );
}
