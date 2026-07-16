# MarketLab — Project Status

> Living status note. Last updated: **2026-07-15**
> Related: [[Core Simulation]] · [[Architecture - Skeleton Core.canvas]]

## Snapshot

**A financial decision-making game**: players join live simulated sessions (12 instruments,
250 bots per book, procedural news shocks) and trade **in** the shared market — real impact,
seeded challenges with a verifiably identical baseline, scoring/leaderboards next. The
original "historical replay platform" framing is retired: replays are out of the spec
(2026-07-15); tick-stamped journals exist for scoring and audit. Local-first, built to host
globally later. Canonical engine description: [[Core Simulation]].

| Area      | Decision                                                                                    |
| --------- | ------------------------------------------------------------------------------------------- |
| Backend   | .NET 8 Web API, Clean Architecture (light) + **MediatR** pipeline                           |
| Frontend  | **React + Vite + TypeScript** (SPA), Bootstrap-ish + custom theme ([[Style Guide]])         |
| Real-time | **SignalR** (Api-layer hubs, consumed via `@microsoft/signalr`)                             |
| Database  | SQL Server via **LocalDB** (`(localdb)\MSSQLLocalDB`, db `MarketSimDb`)                     |
| Auth      | **JWT** access tokens + rehydrating refresh tokens; token rides SignalR as `?access_token=` |
| Time      | **Everything UTC**, front and back; the sim runs on its own simulated clock                 |

## Backend layers (dependency rule: inward only)

```
MarketSimApi (Api)  → Infrastructure + Application
Infrastructure      → Application            (holds only MarketSimDbContext + provider)
Application         → Domain                 (handlers, ports, AND impl classes live here)
Domain              → (nothing)
```

Note: this project keeps **service implementations in `Application/Implementations`**.
Application references EF Core *core* (for `DbSet`/`IMarketSimDbContext`); the SQL provider
stays in Infrastructure. Deliberate trade — "repositories at the Application surface."

## Where things stand (2026-07-15)

- **Done:** auth (JWT + refresh, SignalR access-token), news-shock catalogue + CRUD, the
  full session engine (bots, order books, shocks, warm-up, tick-rate streaming, seeded
  definitions + golden-master determinism tests), session portfolios with live streaming and
  snapshot journal, and **player trading** — order placement into the shared book, order
  log, stop-loss/take-profit ([[Order Placement & Trading]]).
- **Next:** scoring policy + leaderboards ([[Scoring Policy & Leaderboards]], design only),
  per-definition starting cash, route guard / 401-refresh interceptor on the frontend.
- **Later:** hydrating API-key auth scheme, SSO, news article full view, multiplayer-shared
  sessions.
