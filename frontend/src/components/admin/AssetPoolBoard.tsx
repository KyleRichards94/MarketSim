import {useState} from "react";
import {MARKET_SECTORS, symbolsInSector} from "@/lib/market/SymbolCatalogue.ts";

// The asset-pool board (AGB-8). Compose the tradable universe by toggling symbols in their sector
// columns, then order them in the Universe strip — ORDER is a determinism input (it seeds the
// per-symbol streams), so the strip is the authored sequence, drag-reorderable. An empty universe
// means "use the full static grid".
export function AssetPoolBoard({ value, onChange }: { value: string[]; onChange: (codes: string[]) => void }) {
    const [dragIndex, setDragIndex] = useState<number | null>(null);
    const _Selected = new Set(value);

    function Toggle(code: string) {
        if (_Selected.has(code)) {
            onChange(value.filter((existing) => existing !== code));
        } else {
            onChange([...value, code]);
        }
    }

    function Remove(code: string) {
        onChange(value.filter((existing) => existing !== code));
    }

    function Move(index: number, delta: number) {
        const _Target = index + delta;
        if (_Target < 0 || _Target >= value.length) return;
        const _Next = [...value];
        [_Next[index], _Next[_Target]] = [_Next[_Target], _Next[index]];
        onChange(_Next);
    }

    // Live drag-reorder within the Universe strip: as a dragged chip passes over another slot, the
    // order swaps so the drop lands where it looks like it will.
    function HandleReorderOver(overIndex: number) {
        if (dragIndex === null || dragIndex === overIndex) return;
        Move(dragIndex, overIndex - dragIndex);
        setDragIndex(overIndex);
    }

    return (
        <div className="agb-board">
            <div className="row g-3">
                {MARKET_SECTORS.map((sector) => (
                    <div className="col-md-3" key={sector}>
                        <h6 className="ml-section-title">{sector}</h6>
                        <div className="agb-sector-column">
                            {symbolsInSector(sector).map((symbol) => (
                                <button
                                    type="button"
                                    key={symbol.code}
                                    className={`agb-symbol-chip ${_Selected.has(symbol.code) ? "selected" : ""}`}
                                    aria-pressed={_Selected.has(symbol.code)}
                                    onClick={() => Toggle(symbol.code)}
                                >
                                    <span className="ml-symbol">{symbol.code}</span>
                                    <span className="agb-symbol-mark">{_Selected.has(symbol.code) ? "−" : "+"}</span>
                                </button>
                            ))}
                        </div>
                    </div>
                ))}
            </div>

            <h6 className="ml-section-title mt-3">Universe order</h6>
            {value.length === 0 ? (
                <div className="agb-universe-empty">
                    No symbols selected — this game runs the full 12-stock grid. Add symbols above to
                    scope the market.
                </div>
            ) : (
                <>
                    <ol className="agb-universe-strip" aria-label="Selected universe in order">
                        {value.map((code, index) => (
                            <li
                                key={code}
                                className={`agb-universe-item ${dragIndex === index ? "dragging" : ""}`}
                                draggable
                                onDragStart={() => setDragIndex(index)}
                                onDragEnter={() => HandleReorderOver(index)}
                                onDragOver={(event) => event.preventDefault()}
                                onDragEnd={() => setDragIndex(null)}
                            >
                                <span className="agb-universe-index">{index + 1}</span>
                                <span className="ml-symbol">{code}</span>
                                <span className="agb-universe-controls">
                                    <button type="button" aria-label={`Move ${code} earlier`} onClick={() => Move(index, -1)} disabled={index === 0}>↑</button>
                                    <button type="button" aria-label={`Move ${code} later`} onClick={() => Move(index, 1)} disabled={index === value.length - 1}>↓</button>
                                    <button type="button" aria-label={`Remove ${code}`} onClick={() => Remove(code)}>✕</button>
                                </span>
                            </li>
                        ))}
                    </ol>
                    <p className="ml-hint mt-1">Drag to reorder — the sequence feeds the scenario fingerprint.</p>
                </>
            )}
        </div>
    );
}
