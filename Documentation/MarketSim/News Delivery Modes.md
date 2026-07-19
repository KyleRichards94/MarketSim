---
status: v1 SHIPPED (OpenRandom + None, merged to main) — TurnBased is the remaining mode, implementation plan in §10
created: 2026-07-18
updated: 2026-07-19
related: "[[Session Types & Bot Seeding]], [[Game Lobby — Joining Defined Sessions]]"
---

> [!success] Implementation status (2026-07-19)
> **v1 is on main** (commits NDM-1/2/3): `NewsMode { OpenRandom | None }` +
> `NewsSpawnIntervalTicks` live on `SessionDefinition`/`TradingSession`, arrival is resolved
> by `NewsArrivalPolicy` in the engine (digest-bearing, exactly per §2), and the builder has
> the delivery picker (AGB-4/9 v1). `TurnBased` is designed below but **unbuilt** — §10 is
> the working plan for it.

> [!abstract] What this is
> **How news arrives becomes part of the gametype**, not a fixed behaviour. A new
> **`NewsPolicy`** on the `SessionDefinition` selects one of three delivery modes —
> **Open Random**, **Turn-Based**, **None** — so a "day-trading sprint," a "read-and-react
> turn game," and a "pure-numbers bot benchmark" are all just *data*, composed from the same
> engine.
>
> Companion to the shock engine (see news-shock notes / [[Core Simulation]]) and the
> [[Player Bot Builder]] (whose runs want **None**).

# News Delivery Modes

---

## 1. Why

Today news spawns one way: a continuous, seeded trickle of sector shocks. That is *one* feel.
We want more:

- **Open Random** — the current continuous tape. Reactive, fast, always-on.
- **Turn-Based (Waves)** — news arrives in **timed waves**; the market slows or freezes so the
  player can **read, decide, and consolidate**, then acknowledges and time resumes. News should
  be *read*, not reflexively traded — this is the mode that rewards it.
- **None** — no news at all. A pure, number-driven deterministic market. This is the benchmark
  tape for **bot-building runs** ([[Player Bot Builder]]): a bot's score reflects its *strategy*,
  not the luck of the wire.

Like every other session knob, the mode is a **policy on `SessionDefinition`** — new feels are
new data, not new engine ([[Session Types & Bot Seeding]] §2).

---

## 2. The two-layer split (the load-bearing idea)

News delivery decomposes into two *independent* layers, and keeping them apart is what makes
all three modes safe under the determinism model:

| Layer | Owner | Affects the market path? | In the baseline digest? |
|---|---|---|---|
| **Arrival schedule** — *when & how many* shocks spawn | **Engine** (`SessionMarket`) | **Yes** — shocks move prices | **Yes** — it fingerprints the scenario |
| **Delivery pacing** — continuous vs wave-pause / slow-mo | **Hub** (wall-clock) | **No** | **No** — same as tick rate |

This is the *exact same shape* as the span-vs-tick-rate split already trusted in
[[Tick Rate & Streaming]]: the thing that changes the market lives in the engine and is seeded;
the thing that changes *pacing* lives in the hub and can never touch a digest.

> [!important] Why pausing for a wave is determinism-safe
> The baseline market path is `f(seed, span, tickIndex)` — **not** a function of wall time.
> Freezing the sim between ticks so a player can read a wave doesn't change *anything*: two
> players who both reach wave-tick `T` face the byte-identical market at `T`, whether one
> paused 2 seconds and the other 60. A wave pause is a **tick-boundary pause**, and tick
> indices don't advance while frozen.

---

## 3. `NewsPolicy` — the new definition policy

```
NewsPolicy
├─ Mode: OpenRandom | TurnBased | None
├─ (OpenRandom)  SpawnIntervalTicks   — ~1 shock / N ticks / ticker   (current: ~120)
├─ (TurnBased)   TicksPerTurn         — engine ticks the market runs between waves
│                StoriesPerWave       — how many shocks break together at a wave
│                ActionWindow         — how the pause ends (see §4.2)
└─ (shared)      DurationClamp        — shock lifetime in ticks (current: 8–240)
```

`NewsPolicy` joins `SeedPolicy` / `TickRatePolicy` / `DurationPolicy` in the definition bundle.
Its **schedule fields are engine inputs** (they shape the path) and so are folded into the
scenario fingerprint; its **pacing choices are hub-only** and are not.

---

## 4. The three modes

### 4.1 Open Random — the continuous tape *(today's behaviour, formalised)*

- **Arrival:** the existing per-tick seeded spawn — each un-shocked ticker has a small
  probability per tick (`SpawnDueShocks`), lifetimes clamped to `DurationClamp`.
- **Pacing:** continuous. The market never pauses; the **Market Wire** fills as stories break.
- **Determinism:** already fully seeded — "random" means *seeded-stochastic arrival*, not
  nondeterministic. Two runs of a seed break the identical stories at the identical ticks.
- **Use:** free play, day-trading sprints — reactive play where reading the wire mid-flow is
  itself the skill.

### 4.2 Turn-Based — news in Waves (the read-and-react mode)

The market advances in **turns**. Each turn:

```
1. RUN     the engine steps TicksPerTurn ticks at the normal rate (the market moves)
2. WAVE    at the turn boundary, StoriesPerWave shocks break together → wave cards appear
3. FREEZE  delivery pacing drops to a pause (solo) or dramatic slow-mo (competitive)
4. ACTION  the player reads the cards and consolidates — orders queue as normal
5. RESUME  the window ends; queued orders hit the book at the next tick; go to 1
```

- **Arrival:** shocks are **withheld and released in batches** at turn boundaries instead of
  trickling. The wave's stories are still drawn from the seeded catalogue at seeded ticks, so
  the schedule is deterministic — just *clustered*.
- **Pacing (the pause):** this is hub-only and never in the digest. Two flavours of
  `ActionWindow`:
  - **`PlayerPaced`** (solo) — the sim **freezes** until the player hits *acknowledge*. Take
    all the time you want; the cards then animate down into the wire and time resumes.
  - **`Timed(seconds)`** (competitive) — a **bounded slow-mo** window, identical for everyone,
    so no one buys thinking time. Slow-mo reads as more dramatic than a dead stop anyway.
- **Player actioning:** orders placed during the window queue on the hub and execute at the
  next tick boundary — exactly the existing player-order path ([[Order Placement & Trading]]),
  so "consolidate during the pause, it fills on resume" needs no new trade machinery.
- **Scoring/duration:** naturally **turn-budgeted** — a run is *N turns*, not *N wall-seconds*.
  Sessions already end on a tick budget, not wall-clock, so `DurationPolicy: TickBudget` with
  `budget = turns × TicksPerTurn` fits with no new concept.
- **Use:** the flagship "stop, think, react" gametype — the one that makes reading the wire matter.

> [!note] Multiplayer turns
> The sim loop is shared per session, so a shared turn pauses **everyone** together. Solo =
> `PlayerPaced`. Multiplayer = `Timed`, or a *ready-gate* (resume when all players acknowledge,
> with a max timer). The ready-gate is a door left open, not a v1 requirement.

### 4.3 None — the news-free deterministic tape (bot builds)

- **Arrival:** the shock engine **never spawns**. Prices come only from sector drift, the
  valuation anchor, and bot/player interaction.
- **Pacing:** continuous; the **Market Wire is hidden** (there is nothing to report).
- **Determinism:** the cleanest scenario there is — and thanks to **per-purpose RNG stream
  independence** ([[Session Types & Bot Seeding]] §5.3), switching news off doesn't perturb any
  *other* draw sequence: the bot and price streams are untouched, the shock-spawn stream simply
  goes unconsumed. It is not "the same market minus surprises" — it's a distinct, pure baseline.
- **Use:** **bot-building & bot-arena benchmarks** ([[Player Bot Builder]]). A node-graph bot's
  `News Signal` node just always reads null; the bot competes on pure price logic, and its score
  is a clean, reproducible number. This is the "pure number-based determinism" the arena wants.

---

## 5. Determinism & the fingerprint

- **News schedule → digest.** Because arrival shapes the market path, the `NewsPolicy` *schedule*
  fields join the baseline-digest inputs alongside `seed + span + budget + catalogueHash`. So
  Open-Random, Turn-Based, and None runs of the *same seed* are **three different scenarios with
  three different digests** — correct, and consistent with how a catalogue edit forks a
  leaderboard rather than silently corrupting it.
- **Delivery pacing ∉ digest.** Pause vs slow-mo, `PlayerPaced` vs `Timed` — all hub-side,
  wall-clock, provably outside the fingerprint. A slow reader and a fast reader in the same
  turn-based challenge still post comparable, verifiable scores.
- **Golden master:** each seeded definition keeps its pinned digest; adding these modes adds new
  definitions (new digests), it doesn't move existing ones.

---

## 6. How it maps to code

| Concern | Home | Change |
|---|---|---|
| Arrival schedule | `SessionMarket` (`SpawnDueShocks`) | inject the schedule: probability spawn (OpenRandom) · batch-at-turn (TurnBased) · no-op (None) |
| Turn boundaries + pause/slow-mo | `SessionHub` (the sim/broadcast loops) | the sim loop honours a turn cadence and a freeze/slow-mo window — a *pacing* concern, like the tick rate it already owns |
| Wave signalling | wire (`SessionFrame`) | a lightweight **wave event** (turn index, the batch of stories) so the client can raise cards and gate the pause |
| Definition | Domain + DB (`SessionDefinition`) | new `NewsPolicy` columns; seeded gametypes choose a mode |
| Client capture | `useSessionStream` | the Market Wire already edge-detects `activeShock` into `NewsFeedItem`s — waves reuse it; the wave event just drives the *card ceremony* before stories land in the wire |

The engine/​hub division is the whole trick: **spawn** (what the market does) stays in the
deterministic engine; **cadence + freeze** (how it's presented) stay in the hub.

---

## 7. Frontend

- **Wave cards:** on a wave event, the batch's stories rise as cards; the player reads and hits
  *acknowledge* (or the timer expires); the cards then **animate down into the Market Wire** and
  play resumes — the choreography sketched when the wire first landed.
- **Turn indicator:** in Turn-Based, a "Turn 3 / 12" readout and a subtle pending-wave cue.
- **Pause/slow-mo affordance:** the game clock ([[Style Guide]] palette) visibly eases during a
  wave so the slowdown is *felt*, not just functional.
- **None:** the Market Wire panel is hidden entirely; the dashboard is pure price.

---

## 8. Scope & doors left open

- **v1 target:** ship **Open Random** (formalise today's behaviour under the policy) and **None**
  first — both are pure engine config, no new UX. Then **Turn-Based solo** (`PlayerPaced`).
- **Later:** multiplayer turn ready-gate · scripted/tutorial waves (authored, not drawn) ·
  bot-arena *with* news (a news-reactive league, once node bots can read `News Signal`) ·
  mixed cadence (rare "black-swan" waves punctuating an otherwise Open-Random tape).

---

## 9. Open questions for review

1. **Turn-Based duration** — express a run as **turns** (`TicksPerTurn × turns`) as proposed, or
   keep raw tick budgets and treat turns as pure presentation?
2. **Wave grouping** — should a wave be *scheduled* (config says "K stories every T ticks") or
   *emergent* (draw with the normal probability, but hold and release in batches)? Scheduled is
   more legible for competitions; emergent is more organic.
3. **Multiplayer resume** — `Timed` window only for v1, or build the ready-gate up front?
4. **None + bots** — confirm bot benchmarks default to **None**; do we also want an Open-Random
   bot league later (bots that trade the `News Signal`)?
5. **Slow-mo vs hard freeze** for solo Turn-Based — freeze is calmer for learning; slow-mo keeps
   tension. Per-gametype, or one house feel?

---

## 10. TurnBased implementation plan (NDM-4..8) — *prepared 2026-07-19, unbuilt*

Written against the post-refactor backend: `SessionHost` owns the sim/broadcast loops (the
hub is transport only), arrival is already injected via `NewsArrivalPolicy`, and run config
travels as one `SessionRun` record. Recommended answers to §9 are taken as working decisions
— revisit at review if any feel wrong:

- **Q1 → turns are presentation.** Duration stays `DurationPolicy: TickBudget`; the builder
  shows a derived "= N turns" caption. No new duration concept.
- **Q2 → scheduled waves.** `StoriesPerWave` stories drawn from the seeded catalogue at every
  `TicksPerTurn` boundary — legible for competitions, and the digest story is simplest.
- **Q3 → `Timed` only for v1.** The ready-gate stays a door.
- **Q5 → per-gametype `ActionWindow`** (`PlayerPaced` solo default; `Timed(seconds)`
  competitive), since the field exists anyway.

### Tickets

- **NDM-4 · Engine: batched arrival** 🟢 — extend `NewsArrivalPolicy` with
  `TurnBased(TicksPerTurn, StoriesPerWave)`: `SpawnDueShocks` withholds until a turn-boundary
  tick, then draws `StoriesPerWave` shocks from the seeded stream. Schedule fields fold into
  the fingerprint exactly like `NewsSpawnIntervalTicks`. Determinism test: same seed ⇒ same
  wave ticks + stories; different `TicksPerTurn` ⇒ different digest.
- **NDM-5 · Domain/DB: policy columns** 🟢 — `TicksPerTurn`, `StoriesPerWave`,
  `ActionWindowMode` (`PlayerPaced | Timed`), `ActionWindowSeconds` on
  `SessionDefinition` + snapshot onto `TradingSession` (+ `SessionRun`); migration; upsert
  validator ranges; `NewsMode.TurnBased` joins the enum (it already serialises by name).
- **NDM-6 · SessionHost: the pause** 🟢 — the sim loop honours a **tick-boundary freeze** at
  each wave: after stepping the boundary tick it holds (PlayerPaced: until an `AcknowledgeWave`
  hub call from the owner; Timed: for `ActionWindowSeconds`, broadcasting a countdown). Pacing
  only — tick indices don't advance while frozen, so digests are untouched. New wire event
  `"NewsWave"` (turn index, story batch) emitted with the boundary frame; orders placed during
  the freeze queue exactly as they do today and fill on resume.
- **NDM-7 · Client: wave ceremony** 🟢 (needs NDM-6) — wave cards rise on `"NewsWave"`,
  acknowledge (or countdown) ends the window, cards animate down into the Market Wire
  (`useSessionStream` already edge-detects stories — the wave event only drives the ceremony).
  Turn "3 / 12" readout; the GameClock visibly eases during the freeze.
- **NDM-8 · Builder: TurnBased picker** 🟢 (needs NDM-5) — third mode in the AGB news section
  with the cadence/window fields; publish/preview fingerprint picks the schedule up via NDM-4.

### Gotchas carried from the pacing feasibility work

- The **trade smear** ([[Trading Chart & Price History]]) is frame-driven — during a freeze no
  frames arrive, so the tape naturally stills. Ship the boundary frame *before* the freeze so
  the wave's tick smears out while the player reads.
- Shock **durations convert sim-seconds → ticks** (`SessionMarket`), so wave stories at day-long
  spans need durations ≥ half a span or they round to zero ticks.
- A frozen session still holds its `SessionHost` loops; make the freeze cancellation-aware so
  last-subscriber teardown never waits on an acknowledge that will not come.
