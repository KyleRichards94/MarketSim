# MarketLab — Project Status

> Living status note. Last updated: **2026-07-19**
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
| Auth      | **JWT** access tokens + rehydrating refresh tokens; token rides SignalR as `?access_token=`; a **`uid` claim** carries the caller's user GUID |
| Time      | **Everything UTC**, front and back; the sim runs on its own simulated clock                 |

## Backend layers (dependency rule: inward only)

```
MarketSimApi (Api)  → Infrastructure + Application
Infrastructure      → Application            (MarketSimDbContext + provider + Persistence/Repositories)
Application         → Domain                 (handlers, ports, impl services)
Domain              → (nothing)
```

### Shape after the 2026-07-19 decouple/de-dupe refactor

- **`SessionHost`** (Api/Sessions) — a singleton that owns every running market: the
  sim/broadcast loops, portfolio registration, order routing, snapshot/order writers.
  `SessionHub` is now a **thin SignalR transport** that joins groups and forwards calls.
  Scoped services are resolved per operation via `IServiceScopeFactory`.
- **Caller identity is the `uid` claim.** `CallerClaimsExtensions.TryGetCallerUserId()`
  resolves the caller's user GUID straight from the JWT; input ports take caller IDs — no
  more per-interactor username→user lookups. (`Context.UserIdentifier` still carries the
  username for SignalR user-addressing.)
- **One active session per user.** `UserActiveSessionRegistry` (ref-counted, in-memory) +
  `UserActiveSessionPolicy`: starting or joining while connected elsewhere is a conflict;
  `StartSession` returns `RejoinSessionId` so the client re-enters the run it already owns.
- **Application/Sessions layer** — `SessionRun` (one resolved run-config record, with the
  legacy fallbacks in one place), `SessionRunResolver` (definition → session-row snapshot at
  start), `PlayerRunPolicy` (player-layer knobs, never fed to the engine).
- **Feature de-duplication** — shared `UpsertSessionDefinition` / `UpsertNewsEvent` records +
  validators, `SessionDefinitionMapping` / `NewsEventMapping`, `FingerprintSessionDefinition`
  extracted from the publish/preview pair. Repositories moved to
  `Infrastructure/Persistence/Repositories`.

## Where things stand (2026-07-19)

- **Done:** auth (JWT + refresh + `uid` claim, SignalR access-token) · news-shock catalogue +
  CRUD · the full session engine (bots, order books, shocks, warm-up, tick-rate streaming,
  seeded definitions + golden-master determinism tests) · session portfolios with live
  streaming and snapshot journal · **player trading** (orders into the shared book, order log,
  stop-loss/take-profit — [[Order Placement & Trading]]) · **Admin Gametype Builder v1**
  (definition CRUD, per-definition universe, publish fingerprinting, builder UI, backplate
  art — [[Admin Gametype Builder — Tickets]]) · **News Delivery Modes v1** (OpenRandom + None
  as digest-bearing definition policy — [[News Delivery Modes]]) · **portfolio policies**
  (per-definition starting cash + buy-only trade cap, AGB-15/16) · **trade smear** (client
  presentation layer: tape + forming candle walk each frame's prints — see
  [[Trading Chart & Price History]]) · one-active-session policy with reconnect/dismiss.
- **Next (both prepared, see the docs):**
  1. **Turn-Based news waves** — the remaining delivery mode; plan in
     [[News Delivery Modes]] §10.
  2. **Game Lobby — joining defined sessions** — browse published game-types and start/join
     runs from them; plan in [[Game Lobby — Joining Defined Sessions]].
- **Then:** scoring policy + leaderboards ([[Scoring Policy & Leaderboards]], design only —
  unblocks AGB-12) · per-definition BotMix + GamePace re-derive (pacing levers 2–3, see the
  feasibility notes in [[Tick Rate & Streaming]]).
- **Later:** hydrating API-key auth scheme, SSO, news article full view, route guard /
  401-refresh interceptor polish, multiplayer-shared sessions, [[Player Bot Builder]] ·
  **live hosting** — Railway + Hostinger DNS for `developkr.tech` (no new domain);
  runbook in [[Deploying to Railway]].
