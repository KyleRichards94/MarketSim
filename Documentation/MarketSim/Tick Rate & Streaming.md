---
status: IMPLEMENTED 2026-07-11
created: 2026-07-11
related: "[[Session Types & Bot Seeding]]"
---

# Tick Rate & Streaming

The session time model, take two: the **m / hour / day speed presets are retired**. A session
now has a user-facing **tick rate**, and the machinery that makes any tick rate safe — the
**sim/broadcast split with coalescing**.

---

## 1. The model

A **tick is a fixed quantum of market activity**. The same amount of trading happens per tick
no matter how ticks are paced, so **market dynamics are speed-invariant** — the tape looks the
same at 50ms as at 500ms, just faster. Two knobs replace the old speed dial, one per audience:

| Knob | Who sets it | What it does | What it can NEVER do |
|---|---|---|---|
| **`SimSpanPerTickSeconds`** — the *horizon* | The **designer**, fixed per `SessionDefinition` | Labels the sim calendar (1 tick = 1 sim-second for day-trading game-types, 1 trading day for portfolio ones) and paces shock calendars | Change volume or per-tick volatility |
| **`TickRateMs`** — the *pacing* | The **user** (free play) or locked (competitions), clamped server-side to **25–2000ms** | How many wall-milliseconds between engine ticks — the throttle you drag | Change the market path at all |

**The BASELINE market path is a pure function of `(seed, span, tick index)`** — "baseline"
meaning no player has traded; player orders share the bots' books and legitimately perturb
the path from that tick on ([[Core Simulation]] §6). The tick rate is not an engine input —
it lives entirely in the hub — so it cannot affect the baseline digest even in principle.
This *upgrades* the determinism story: the old speed level was baked into a challenge's
fingerprint; the tick rate never is. (This finally realises the fixed-timestep ideal from
[[Session Types & Bot Seeding]] §5 that the span-scaling model had to compromise on.)

### What changed in the engine
- `TickContext` lost `VolumeScale` / `VolatilityScale` — all the sqrt-time scaling and caps in
  the strategies collapsed into plain constants. One market tuning, valid at every speed.
- **Shock lifetimes are tick-based**: a template's simulated duration converts to ticks by the
  session's span, clamped to **8–240 ticks**, and shocks spawn at a tick-based rate
  (~1 per 120 ticks per ticker). News *feels* the same at every horizon — a portfolio session's
  "Historic" shock no longer expires inside a single tick, a sprint's no longer outlives the round.
- `SessionMarket.SetSpeed` is gone; the market exposes only `Step()` and the config's span.

---

## 2. Why direct tick-rate control is safe: the sim/broadcast split

The concern with letting users drag the rate to 50ms was ping and server stress. Decomposed:
**compute** was never the ceiling (a step costs ~0.3ms), **ping is a red herring** for one-way
streaming, and the real cost was **network egress** — frames per second × frame size × clients.
So the hub now runs two loops per session instead of one:

```
SIM LOOP        step → queue → delay(TickRateMs)          25ms floor, user-throttled
                     │  (coalescing buffer, lock-swapped)
BROADCAST LOOP  delay(max(TickRateMs, 100ms)) → coalesce pending ticks → 1 frame
```

- The **sim loop** advances one tick per `TickRateMs` and queues each `SessionTick`.
- The **broadcast loop** ships at most one frame per **100ms** (`MinBroadcastIntervalMs`),
  merging everything since the last frame: latest books/prices/shocks per instrument, the
  ticks' orders/trades concatenated in order, **capped at 300 rows per instrument** so frame
  size is bounded no matter what.
- The wire type is `SessionFrame(SimTime, TickRateMs, TicksCovered, Instruments)` — at 50ms the
  client receives ~10 fps of frames each covering 2 ticks, not 20 fps of everything.

Consequences: cranking the dial speeds the market without multiplying bandwidth; laggy clients
get chunkier frames instead of a growing backlog; jitter only affects display smoothness. The
guardrails: rate clamp 25–2000ms, broadcast floor 100ms, per-instrument row cap.

*(Player trade orders landed 2026-07-15 and inherit this model cleanly: orders queue on hub
threads and execute at the next tick boundary, so input latency is bounded by the tick rate
and every order is tick-stamped — see [[Order Placement & Trading]].)*

---

## 3. Competitions under the new model

- `SpeedPolicy` → **`TickRatePolicy`** (`UserControlled` / `Locked`). `SetSpeed` → **`SetTickRate(ms)`**
  on the hub; locked game-types throw, everything is clamped.
- A competition's wall-clock time limit = `TickBudget × TickRateMs`, both locked — every
  competitor gets the identical decision cadence *and* the identical market slice.
- The run row (`TradingSession`) snapshots `SimSpanPerTickSeconds`, `TickRateMs`,
  `TickRateLocked`, `TickBudget` at start, as before.

### Seeded definitions (reseeded)

| Definition | Horizon (span/tick) | Pacing | Budget | Wall time | Sim coverage |
|---|---|---|---|---|---|
| Free Play | 1 sim-second | user, opens 500ms | ∞ | — | — |
| Day Trader Sprint | 1 sim-second | **locked 250ms** | 1200 | 5 min | 20 sim-minutes |
| Intraday Rush | 1 sim-minute | **locked 500ms** | 1800 | 15 min | 30 sim-hours (~a week) |
| Portfolio Master | 1 trading day (6.5h) | **locked 500ms** | 600 | 5 min | ~2.4 sim-years |

Baseline digests regenerated for the new engine (digest = seed + span + budget; rate excluded
by construction) and pinned in `SeedData` + the DB via migration; the golden-master test guards
them as before.

---

## 4. Frontend

- The speed pills are replaced by a **tick-rate slider** (25–2000ms, right = faster) in the
  session control row, live-updating a `{n}ms` readout; the hub echoes the authoritative rate
  back on every frame (`tickRateMs`), so all clients converge on the truth.
- `SessionTick` (client type) is now the frame: `{simTime, tickRateMs, ticksCovered, instruments}`.
  Charts consume coalesced frames exactly as before — the price series is just denser per frame
  at high rates.

## 5. Knobs (all constants, one place each)

| Knob | Where | Value |
|---|---|---|
| Rate clamps | `SessionHub` | 25–2000ms |
| Broadcast floor | `SessionHub` | 100ms |
| Frame row cap | `SessionHub` | 300 orders + 300 trades / instrument |
| Shock spawn interval | `SessionMarket` | ~1 per 120 ticks per ticker |
| Shock duration clamp | `SessionMarket` | 8–240 ticks |
| Population scale | `MarketSimulation` | 10× (stress testing) |
