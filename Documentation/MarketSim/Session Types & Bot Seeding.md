---
status: IMPLEMENTED 2026-07-11 (build-order steps 1–5; step 6 mocked up in [[Scoring Policy & Leaderboards]], not implemented)
created: 2026-07-07
related: "[[Trading bot architecture]]"
---

> [!success] Implementation status (2026-07-11)
> Steps 1–5 are built and verified: pinned PRNG (`SplitMix64` + `Xoshiro256StarStar`) with per-entity streams via `SimulationSeed`; all wall-clock and `Random.Shared` purged from the sim; `TickDigest` (SHA-256 chain) + golden-master tests in `MarketSimApi.Tests`; `SessionDefinition` (Seed/Speed/Duration policies) + snapshotting `TradingSession`; hub enforces locked speed and ends budgeted runs with a `SessionEnded` event. **DB seeds 4 game-types** — Free Play + 3 seeded challenges (Day Trader Sprint, Intraday Rush, Portfolio Master) with pinned catalogue hash + baseline digests. E2E-verified: two independent runs of the same challenge streamed byte-identical frames; `SetSpeed` on a locked run is rejected.
>
> **One adaptation from §5:** a global fixed-`dt`-with-steps-per-frame core was not adopted — at `dt` = 500 ms, a 1-day/tick frame would need ~46,800 core steps per 500 ms (computationally infeasible). Instead each definition **locks its own time step** (the speed preset), which is exactly the "set time steps" competitions need; cross-speed path identity is not required because ranked runs lock the speed. Free play keeps the movable dial.

> [!important] Superseded (2026-07-11): the speed-preset model above was replaced by the **tick-rate model** — a tick is a fixed activity quantum, the definition fixes `SimSpanPerTickSeconds` (horizon), and the user paces the session with a clamped `TickRateMs` that can never affect the market path. This fully realises §5's "speed = pure pacing" ideal. See [[Tick Rate & Streaming]].

> [!important] Resolved (2026-07-15): **market impact is real, always** — players trade in the
> same order book as the bots; the price-taker alternative (and with it a per-definition
> `MarketImpactPolicy`) was rejected. §1's framing was and remains the spec: the seed
> guarantees an identical *baseline*; a player's trades legitimately diverge their own copy.
> Consolidated current description: [[Core Simulation]]; implementation:
> [[Order Placement & Trading]].

# Session Types & Bot Seeding

Design plan for (a) making the **session** extensible to many play styles — starting with **seeded challenge** and free play — and (b) the **bot seeding system** that makes a scenario reproducible so leaderboards are fair.

> Companion to the bot design in [[Trading bot architecture]]. This is the *how sessions are configured & made fair* layer; that canvas is the *what the bots do* layer.

---

## 1. Why

- **Competitions** need a **fixed time-step** and a **fixed time limit** (5 min, 15 min…). Some are **day-trading** (fast ticks), some are **portfolio** (1-day/tick over the round).
- **Free play** lets the user change ticks (speed) freely.
- Two different users must be able to run the **same seeded scenario** and get a **verifiably identical baseline market**, so **high-score boards** mean something. Their trades legitimately diverge *their own* copy — that divergence is the game.

This is fairness/parity across independent runs — **not** video-style replay.

---

## 2. Design principles

1. **Session type = data (`SessionDefinition`), not a class hierarchy.** Composed of small policies (seed, speed, duration, scoring…). New styles = new data/combinations, portal-editable. This is the "game-type" the News CRUD portal was always meant to author (see [[Trading bot architecture]] / news-shock notes).
2. **Fixed-timestep core; speed is pacing.** The market advances by a fixed sim-`dt`; "speed" only sets how many core steps batch per broadcast frame. The seeded market path over sim-time is identical regardless of speed → competitions are fair and reproducible.
3. **Server-authoritative + seed-injected.** The engine owns the clock; all randomness comes from an injected seeded source — never `Random.Shared` / `DateTime.UtcNow`. Clients send actions, receive a view; they can't compute (or forge) their own score.

---

## 3. The session model — three layers

| Layer | What it is | Lives in |
|---|---|---|
| **`SessionDefinition`** (game-type) | The *rules*: seed policy, speed policy, duration, universe / bot-mix, scoring, instance mode, market-impact. Persisted, portal-editable. | Domain + DB |
| **`TradingSession`** (a run) | An *instance* of a definition: resolved `Seed`, `DefinitionId`, player, lifecycle (`Scheduled → Running → Ended`), tick budget. Extend the existing entity. | Domain + DB |
| **`SessionMarket` / engine** | The in-memory simulation for a run, built from `(definition, seed)`. | Application / Simulation |

### 3.1 Policy composition (the extensibility seam)

`SessionDefinition` bundles small, swappable policies:

- **`SeedPolicy`** — `Fixed(seed)` (challenge: same for everyone) · `RandomPerRun` (free play).
- **`SpeedPolicy`** — `Locked(level)` (competition; `SetSpeed` rejected) · `UserControlled(initial, bounds)` (free play).
- **`DurationPolicy`** — `Unbounded` (free play) · `TickBudget(n)` (competition; auto-ends).
- *(later)* **`ScoringPolicy`** (P&L / objective → leaderboard), **`UniverseSpec` / `BotMix`**. *(A `MarketImpactPolicy` was floated here — resolved 2026-07-15: impact is real for every session type, no policy needed.)*

New session style = a new bundle (occasionally one new policy impl). Adding *Multiplayer*, *Tutorial*, *Time-attack* later touches data + maybe one policy — **not the engine**.

---

## 4. Session types

### Ship first
- **Seeded Challenge** — `Fixed` seed · `Locked` speed · `TickBudget` · `Solo` · `Scoring = Pnl`. Two variants by locked speed:
  - **Day-trading** — fast / real-time-ish ticks.
  - **Portfolio** — 1-day/tick.
- **Free Play** — `RandomPerRun` · `UserControlled` speed · `Unbounded` · no scoring. (Essentially today's behavior, recast as one definition.)

### Door left open
Multiplayer-shared · Tutorial (scripted shocks) · Time-attack · Draft / league — all just new definitions / policies.

---

## 5. Speed & time-limit semantics (fairness-critical)

- Internal `dt` is **fixed**; a **`SpeedPreset` = steps-per-frame**. Real-time = 1 step/frame; 1-day/tick = N steps/frame. The market over sim-time is seed-deterministic either way.
- A competition's "5 min / 15 min" is converted **once** into a **fixed tick/frame budget** (`budget = timeLimit × frameRate`) stored on the run. The session ends on the **budget, not wall-clock** — so lag, disconnects, or a slow client can't change the market slice a player faces. UX still shows "~5 min".
- Locked speed × budget = a bounded, identical, deterministic slice of the seeded process → **portfolio** (1-day/tick over 5 min ≈ years of daily bars) vs **day-trading** (fast ticks over 5 min ≈ intraday) fall out of the same machinery.

---

## 6. The bot seeding system

**Goal:** `seed` (+ pinned catalogue/config) ⇒ bit-identical baseline market on any run.

1. **Pinned PRNG, not `System.Random`.** Implement a small, spec'd generator (SplitMix64 for seeding + xoshiro256\*\* / PCG for streams) so a *published* seed means the same thing across .NET versions and next month. `IRandomSource` interface, injected everywhere.
2. **`SimulationSeed`** = master `long` + a hash of the scenario inputs (universe, bot-mix, **catalogue version**). Pinning the catalogue hash means "same seed" implies "same news set."
3. **Per-entity RNG streams**, not one shared stream. Derive independent sub-streams by mixing ids:
   - `stream(openingPrices)`, `stream(sectorPressure)`, `stream(shockSpawn, instrumentId)`, `stream(shockSelect, instrumentId)`, `stream(bot, instrumentId, botId)`.
   - Mixing = `SplitMix64(masterSeed ^ hash(purpose, ids))`. **Adding a new consumer in one place doesn't perturb any other stream**, and instruments can later run in parallel and stay deterministic.
4. **Thread it through:** `SessionMarket(definition, SimulationSeed)` → each `MarketSimulation` gets its instrument streams → each `TradingBot` / strategy gets its own bot stream. No strategy ever touches global state.

### 6.1 Purge current nondeterminism (all present in today's code)
- `Random.Shared` → injected streams.
- `DateTime.UtcNow` (in `SeedLiquidity`, order/trade stamps) → **sim clock only**.
- `Dictionary` / `GroupBy` iteration (`ActiveShockByTicker`, catalogue) → **ordered** iteration (float sums aren't associative — order changes the last bit).
- Catalogue query `AllAsync` → add **`ORDER BY Id`**.
- `volatile m_SpeedLevel` mutated mid-tick → **queue control changes, apply at tick boundaries**.

### 6.2 Determinism scope (decision)
Same-runtime bit-exact (doubles fine, simplest) **vs** portable archives (pin PRNG + consider fixed-point price math). Recommend **same-runtime first**, since the sim is server-authoritative anyway.

---

## 7. Verification — proving "verifiably identical"

- **Tick digest:** hash the ordered `(price, trades, top-of-book, active shocks)` across all instruments per tick → a rolling checksum.
- **Golden-master test:** run headless twice from one seed → assert equal digest streams; pin the digest for a known seed in CI, so any reintroduced nondeterminism turns the build red.
- **Headless stepper:** extract the loop body into a pure `Step()` the hub *paces*. Enables the tests, a stored **baseline hash** on each `SessionDefinition`, and server-side re-derivation for anti-cheat.

---

## 8. Build order (mapped to current code)

1. **Seed plumbing** — `IRandomSource` + PRNG, `SimulationSeed`, stream factory; replace `Random.Shared`, remove `DateTime.UtcNow`, order the catalogue query. → single runs reproducible. *(Do this alongside the archetype work — each new strategy takes an injected stream.)*
2. **Fixed-timestep + headless `Step()`** — split physics from pacing; hub becomes a pacer. → speed-independent, testable.
3. **Determinism test** — tick digest + golden-master.
4. **`SessionDefinition` + policies** — introduce the config model; refactor `SessionMarket` / hub to consume it; recast today's behavior as the "Free Play" definition.
5. **Challenge mode** — extend `TradingSession` (Seed, DefinitionId, lifecycle, tick budget); solo instance; locked speed + auto-end; `StartSession` takes a definition.
6. **Scoring + leaderboard** — `ScoringPolicy`, leaderboard entity keyed by definition.

Steps **1–3 are the seeding system**; **4–6 are the extensible session model**. 1–3 are also just good hygiene, independent of everything else.

---

## 9. Open decisions to lock

1. **Determinism scope** — same-runtime bit-exact (recommended) vs portable archives.
2. **Duration unit** — confirm competitions end on a **fixed tick budget** (fair) with "5 min" as display, not literal wall-clock.
3. ~~**Market impact for ranked**~~ — RESOLVED 2026-07-15: **real impact, always** (one shared book; price-taker rejected). See [[Order Placement & Trading]].
4. **Where policies live** — `SessionDefinition` + policies in **Domain** (pure rules), engine wiring in **Application**.
