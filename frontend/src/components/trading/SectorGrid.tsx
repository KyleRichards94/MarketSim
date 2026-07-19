import {useMemo} from "react";
import {InstrumentCard} from "@/components/trading/InstrumentCard.tsx";
import type {ChartMode} from "@/components/charts/ChartMode.ts";
import type {SmearedMarketView} from "@/lib/market/SmearedMarketView.ts";
import type {MarketTick} from "@/types/Sessions/MarketTick.ts";
import type {PlayerOrderView} from "@/types/Sessions/Orders.ts";

// The 4x3 grid: one column per sector, three instruments each.
export function SectorGrid({instruments, marketView, chartMode, onSelect, orders = [], columnClass = "col-md-3"}: {
    instruments: MarketTick[];
    marketView: SmearedMarketView;
    chartMode: ChartMode;
    onSelect: (symbol: string) => void;
    orders?: PlayerOrderView[];
    columnClass?: string;
}) {
    const workingBySymbol = useMemo(() => {
        const grouped = new Map<string, PlayerOrderView[]>();
        for (const order of orders) {
            if (order.status !== "Working") continue;
            const symbolOrders = grouped.get(order.symbol);
            if (symbolOrders)
                symbolOrders.push(order);
            else
                grouped.set(order.symbol, [order]);
        }
        return grouped;
    }, [orders]);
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
                        <InstrumentCard key={inst.symbol} inst={inst} marketView={marketView}
                                        chartMode={chartMode} onSelect={onSelect}
                                        workingOrders={workingBySymbol.get(inst.symbol) ?? []}/>
                    ))}
                </div>
            ))}
        </div>
    );
}
