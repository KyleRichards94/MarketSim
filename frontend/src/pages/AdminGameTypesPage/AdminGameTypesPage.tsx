import {useEffect, useState} from "react";
import {Link} from "react-router-dom";
import {BackplateUrl, GetDefinitions} from "@/lib/api/GameTypes/GameTypesApi.ts";
import type {SessionDefinition} from "@/types/GameTypes/SessionDefinition.ts";

// The admin game-type catalogue (AGB-6): every published + draft game-type, with a route into the
// builder to author a new one or edit an existing one.
export function AdminGameTypesPage() {
    const [definitions, setDefinitions] = useState<SessionDefinition[] | null>(null);
    const [error, setError] = useState<string | null>(null);

    useEffect(() => {
        GetDefinitions().then((result) => {
            if (result.ok) setDefinitions(result.data.definitions);
            else setError(result.error.detail ?? "Failed to load game-types.");
        });
    }, []);

    return (
        <main className="agb-list p-4">
            <div className="d-flex align-items-center justify-content-between flex-wrap gap-2">
                <h1 className="ml-brand mb-0">Game-types</h1>
                <Link className="ml-btn-cta" to="/admin/game-types/new">+ New game-type</Link>
            </div>

            {error && <div className="ml-ticket-error mt-3">{error}</div>}
            {!definitions && !error && <p className="ml-hint mt-3">Loading…</p>}

            <div className="row g-3 mt-1">
                {definitions?.map((definition) => (
                    <div className="col-md-4" key={definition.id}>
                        <Link className="ml-card ml-card-clickable d-block text-decoration-none" to={`/admin/game-types/${definition.id}`}>
                            {/* The backplate: the card's art strip when set, the hatch placeholder when not. */}
                            {definition.backplateImageRef
                                ? <img className="agb-card-backplate" src={BackplateUrl(definition.backplateImageRef)} alt="" />
                                : <div className="agb-card-backplate ml-placeholder" />}
                            <div className="d-flex justify-content-between align-items-baseline">
                                <span className="ml-symbol">{definition.name}</span>
                                <span className={`ml-change ${definition.baselineDigest ? "up" : "down"}`}>
                                    {definition.baselineDigest ? "published" : "draft"}
                                </span>
                            </div>
                            <p className="ml-news-body mt-1 mb-2">{definition.description}</p>
                            <div className="ml-quote-row">
                                <span>{definition.seedPolicy} · {definition.durationPolicy}{definition.newsMode === "None" && " · no news"}</span>
                                <span>{definition.universeSymbols.length > 0 ? `${definition.universeSymbols.length} stocks` : "full grid"}</span>
                            </div>
                        </Link>
                    </div>
                ))}
            </div>
        </main>
    );
}
