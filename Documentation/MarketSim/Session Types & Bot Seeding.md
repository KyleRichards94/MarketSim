---
status: IMPLEMENTED (sessions/policies/seeding 2026-07-11; scoring still design-only)
created: 2026-07-07
related: "[[Core Simulation]]"
---

> [!success] Status
> Everything below except scoring is implemented and verified: pinned PRNG
> (`SplitMix64` + `Xoshiro256StarStar`) with per-entity streams via `SimulationSeed`,
> `TickDigest` + golden-master tests, `SessionDefinition`/`TradingSession` with locked pacing
> and tick budgets, and 4 seeded game-types in the DB (Free Play + 3 challenges) with pinned
> catalogue hash + baseline digests. Later resolutions folded in: the speed-preset model this
> note originally designed was replaced by the **tick-rate model** ([[Tick Rate & Streaming]]);
> **market impact is real, always** — players trade in the bots' books, no `MarketImpactPolicy`
> ([[Order Placement & Trading]]); determinism scope is **same-runtime bit-exact, baseline
> (no-player) only** ([[Core Simulation]] §6). Scoring (the sixth step) remains a design
> sketch: [[Scoring Policy & Leaderboards]].

# Session Types & Bot Seeding

Design for (a) making the **session** extensible to many play styles — starting with **seeded
challenge** and free play — and (b) the **bot seeding system** that makes a scenario
reproducible so leaderboards are fair.

> Companion to the bot design in [[Trading bot architecture]]. This is the *how sessions are
> configured & made fair* layer; that canvas is the *what the bots do* layer.

---

## 1. Why

- **Competitions** need a **fixed time-step** and a **fixed time limit** (5 min, 15 min…). Some are **day-trading** (fast ticks), some are **portfolio** (1-day/tick over the round).
- **Free play** lets the user change pacing freely.
- Two different users must be able to run the **same seeded scenario** and get a **verifiably identical baseline market**, so **high-score boards** mean something. Their trades legitimately diverge *their own* copy — that divergence is the game.

This is fairness/parity across independent runs — **not** video-style replay.

---

## 2. Design principles

1. **Session type = data (`SessionDefinition`), not a class hierarchy.** Composed of small policies (seed, pacing, duration, scoring…). New styles = new data/combinations, portal-editable. This is the "game-type" the News CRUD portal was always meant to author (see [[Trading bot architecture]] / news-shock notes).
2. **Fixed activity quantum; pacing is separate.** A tick is a fixed quantum of market activity; the definition fixes what a tick *represents* (`SimSpanPerTickSeconds`) and wall-clock pacing (`TickRateMs`) is not an engine input at all — see [[Tick Rate & Streaming]]. The seeded baseline path over ticks is identical at any pacing → competitions are fair and reproducible.
3. **Server-authoritative + seed-injected.** The engine owns the clock; all randomness comes from an injected seeded source — never `Random.Shared` / `DateTime.UtcNow`. Clients send actions, receive a view; they can't compute (or forge) their own score.

---

## 3. The session model — three layers

| Layer | What it is | Lives in |
|---|---|---|
| **`SessionDefinition`** (game-type) | The *rules*: seed policy, tick-rate policy, duration, universe / bot-mix, scoring, instance mode. Persisted, portal-editable. | Domain + DB |
| **`TradingSession`** (a run) | An *instance* of a definition: resolved `Seed`, `DefinitionId`, player, lifecycle (`Scheduled → Running → Ended`), tick budget. | Domain + DB |
| **`SessionMarket` / engine** | The in-memory simulation for a run, built from `(definition, seed)`. | Application / Simulation |

### 3.1 Policy composition (the extensibility seam)

`SessionDefinition` bundles small, swappable policies:

- **`SeedPolicy`** — `Fixed(seed)` (challenge: same for everyone) · `RandomPerRun` (free play).
- **`TickRatePolicy`** — `Locked` (competition; `SetTickRate` rejected) · `UserControlled` (free play, clamped 25–2000ms).
- **`DurationPolicy`** — `Unbounded` (free play) · `TickBudget(n)` (competition; auto-ends). A competition's "5 min" is converted **once** into `TickBudget × TickRateMs` at authoring time — sessions end on the **budget, never wall-clock**, so lag or disconnects can't change the market slice a player faces.
- *(later)* **`ScoringPolicy`** (P&L / objective → leaderboard), **`UniverseSpec` / `BotMix`**.

New session style = a new bundle (occasionally one new policy impl). Adding *Multiplayer*, *Tutorial*, *Time-attack* later touches data + maybe one policy — **not the engine**.

---

## 4. Session types

### Shipped
- **Seeded Challenge** — `Fixed` seed · `Locked` rate · `TickBudget` · `Solo`. Two flavours by horizon: **day-trading** (1 sim-second/tick) and **portfolio** (1 trading day/tick). Scoring pending.
- **Free Play** — `RandomPerRun` · `UserControlled` rate · `Unbounded` · no scoring.

### Door left open
Multiplayer-shared · Tutorial (scripted shocks) · Time-attack · Draft / league — all just new definitions / policies.

---

## 5. The bot seeding system

**Goal:** `seed` (+ pinned catalogue/config) ⇒ bit-identical baseline market on any run
(baseline = until a player trades — [[Core Simulation]] §6). Scope is **same-runtime
bit-exact** (doubles are fine); portable archives were considered and rejected as unneeded —
the sim is server-authoritative.

1. **Pinned PRNG, not `System.Random`.** A small, spec'd generator (SplitMix64 for seeding + xoshiro256\*\* for streams) so a *published* seed means the same thing across .NET versions and next month. `IRandomSource` interface, injected everywhere.
2. **`SimulationSeed`** = master `long` + a hash of the scenario inputs (universe, bot-mix, **catalogue version**). Pinning the catalogue hash means "same seed" implies "same news set."
3. **Per-entity RNG streams**, not one shared stream. Independent sub-streams by mixing ids:
   - `stream(openingPrices)`, `stream(sectorPressure)`, `stream(shockSpawn, instrumentId)`, `stream(shockSelect, instrumentId)`, `stream(bot, instrumentId, botId)`.
   - Mixing = `SplitMix64(masterSeed ^ hash(purpose, ids))`. **Adding a new consumer in one place doesn't perturb any other stream**, and instruments could later run in parallel and stay deterministic.
4. **Threaded through:** `SessionMarket(definition, SimulationSeed)` → each `MarketSimulation` gets its instrument streams → each `TradingBot` / strategy gets its own bot stream. No strategy ever touches global state. Timestamps come from the sim clock only; every collection iterates in a fixed order (float sums aren't associative — order changes the last bit).

---

## 6. Verification — proving "verifiably identical"

- **Tick digest:** hash the ordered `(price, trades, top-of-book, active shocks)` across all instruments per tick → a rolling checksum (surfaced to players as the scenario chip).
- **Golden-master test:** run headless twice from one seed → assert equal digest streams; the digests for the three seeded challenges are pinned in `SeedData` and CI, so any reintroduced nondeterminism turns the build red.
- **Headless stepper:** the engine is a pure `Step()` the hub *paces* — enabling the tests, the stored **baseline digest** on each `SessionDefinition` (catalogue edits fork a leaderboard rather than silently corrupting it), and server-side re-derivation for anti-cheat ([[Scoring Policy & Leaderboards]] §4).
