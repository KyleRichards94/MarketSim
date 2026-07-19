---
status: CANONICAL — consolidated 2026-07-15
created: 2026-07-15
related: "[[Order Placement & Trading]]"
---

# Core Simulation

The single canonical description of the MarketSim engine as it exists today. The dated
design notes ([[Session Types & Bot Seeding]], [[Tick Rate & Streaming]],
[[Portfolios & Snapshots]], [[Order Placement & Trading]], the
[[Trading bot architecture.canvas|bot canvas]]) hold the detail and the history of how each
piece was decided; **where an older note disagrees with this one, this one wins.**

## 1. The model in one paragraph

A session is **one shared market**: 12 instruments (4 sectors × 3), each with a single
price-time-priority order book that **bots and players trade in together**. The engine
advances in **ticks** — a tick is a fixed quantum of market activity, paced in wall-time by a
user-adjustable tick rate that can never alter what happens inside a tick. All randomness
comes from per-entity streams derived off a published scenario seed, so **two runs of the
same seed produce a bit-identical market for as long as nobody trades — and the moment a
player acts, they perturb the shared books and the run legitimately becomes their own.**
That scoped guarantee is the whole point: every competitor starts from a verifiably
identical world (digest-checked), and their divergence from it *is* the game. There is no
replay system; tick-stamped journals exist for scoring and audit.

## 2. Anatomy — who owns what

```
SessionHub (Api)                         one per server; static registry of running sessions
 └─ RunningSession                       one per active session id
     ├─ SIM LOOP        every TickRateMs: SessionMarket.Step() → queue tick + player events
     ├─ BROADCAST LOOP  every ≥100ms: coalesce queued ticks → "SessionTick" frame to group,
     │                  mark portfolios → "PortfolioUpdate", ship "OrderUpdate"s, journal
     └─ registered portfolios (SessionPortfolioState, one per authenticated user)

SessionMarket (Application/Simulation)   the session's world: sim clock, tick index,
 │                                       news-shock engine, sector pressure, player routing
 └─ 12 × MarketSimulation                one instrument: anchor price, bot population (250),
      └─ OrderBook                       THE shared book — every order, bot or player,
                                         goes through the same Submit()
```

The market is **single-threaded by design**: only the sim loop steps it. Hub threads touch
exactly two thread-safe seams — the player-command queues (place/cancel) and the pending-tick
/ pending-event buffers the broadcast loop drains.

## 3. One tick, phase by phase

`SessionMarket.Step()` — the only way time advances (warm-up uses the same call):

1. **Clock** — tick index +1, sim clock += `SimSpanPerTickSeconds`.
2. **News** — expire finished shocks; roll each ticker's spawn stream (consumed every tick to
   keep draws aligned); resolve each instrument's net directional pressure = sector baseline
   + shock + same-sector propagation + cross-sector flow-on.
3. Then per instrument, `MarketSimulation.Step()`:
   1. **Anchor** — fair value drifts (Brownian √time; shocks re-price it), and the gap to
      anchor leans on the tick's pressure (the runaway-price guardrail).
   2. **Band** — the circuit-breaker band for this tick: ±10% of the tick-open price. Every
      order this tick, bot or player, is clamped into it.
   3. **Player flow** — queued placements and cancels drain; armed stop-loss/take-profit
      triggers compare last price and fire. Everything submits through the same
      `OrderBook.Submit` (a "market" order is an aggressive limit at the band edge;
      remainders rest as real depth). Fills settle into portfolios immediately (escrow —
      see §5).
   4. **Bots** — 30–120 of the 250 act, reading price history / book depth / imbalance /
      shock signal / anchor, submitting through the identical path. A bot hitting a resting
      player order settles the player's side on the spot.
4. Everything that happened becomes the tick's `MarketTick` (tape + top-8 depth per side)
   and the player-order lifecycle events.

## 4. Time: two knobs, strictly separated

| Knob | Owner | Effect |
|---|---|---|
| `SimSpanPerTickSeconds` (horizon) | designer, fixed per `SessionDefinition` | what a tick *represents* (1 sim-second for sprints … 1 trading day for portfolio types); paces shock calendars |
| `TickRateMs` (pacing) | user (free play) / locked (competitions), clamped 25–2000ms | wall-time between ticks; **not an engine input** — lives entirely in the hub |

The broadcast loop is independently floored at 100ms and coalesces ticks into bounded frames,
so cranking the rate speeds the market without multiplying egress ([[Tick Rate & Streaming]]).
Competitions lock rate + tick budget, so every competitor gets the same decision cadence and
the same market slice; sessions end on the budget, never wall-clock.

## 5. Participants

**Bots** — 250 per instrument from 10 archetypes (market-makers, momentum, mean-reversion,
value-anchor, herd, leveraged-long, short-seller, news-overreactor, whale, noise — behaviour
in the [[Trading bot architecture.canvas|bot canvas]]). The population recipe is the
confined `BotMix` class (`BotMix.Default` today; a custom mix can be handed to the market
via `SessionMarketConfig`, the seam for per-definition populations). The mix is part of the
scenario — a different mix is a verifiably different market, pinned by a determinism test.
Each bot owns a seeded random stream keyed by (symbol, index) — adding a consumer never
perturbs another stream.

**Players** — authenticated joiners get one portfolio per (user, session) (spectators just
watch). Orders arrive via hub `PlaceOrder`, execute inside the next tick, and are first-class
market activity: they consume depth, rest, print on the shared tape (tagged `player`,
anonymous), and move price. Because a resting order can be filled by a bot many ticks later,
placement **escrows** the worst case — buys reserve `limit × qty` cash, sells reserve the
shares — so a fill can never bounce; fills settle from escrow and write through to the
portfolio row. Types: Market, Limit, StopLoss, TakeProfit (armed per-tick trigger watch,
sell-only, no escrow while armed so brackets work). Full detail:
[[Order Placement & Trading]].

**Seed liquidity** — each book opens pre-primed with resting depth either side of the
seeded opening price, so there is something to trade against from tick 1.

## 6. Determinism — exactly what is guaranteed

> **Guarantee:** same `(seed, catalogue hash, span, tick count)` ⇒ bit-identical market,
> **for as long as no player order has been placed.** Nothing more.

- **What it's for:** fair seeded challenges (everyone verifiably faces the same world —
  surfaced as the scenario digest chip), golden-master CI tests, and anti-cheat
  re-derivation (re-run the seed, inject the tick-stamped order log, recompute the score).
- **What it is not:** a replay system (dropped from spec), and not a promise that a run
  stays on the baseline after a player acts — player impact on the market is real and
  intended.
- **How it's kept (for the no-player path):** pinned PRNG (SplitMix64 + xoshiro256**),
  per-entity streams, sim-clock-only timestamps, ordered iteration everywhere, catalogue
  hash folded into the seed, and `TickDigest` golden-master tests pinning the three seeded
  challenge definitions.

## 7. Guardrails

| Guardrail                                                        | Where                   | What it stops                          |
| ---------------------------------------------------------------- | ----------------------- | -------------------------------------- |
| Circuit-breaker band (±10%/tick, everyone)                       | `MarketSimulation`      | one tick gapping the market            |
| Anchor pull (gain 3.0, cap 0.5 pressure)                         | `MarketSimulation`      | runs compounding away from fair value  |
| Rate clamp 25–2000ms + 100ms broadcast floor + 300-row frame cap | `SessionHub`            | unbounded egress                       |
| Escrow (cash/shares at placement)                                | `SessionPortfolioState` | phantom fills on resting player orders |
| Order sanity (qty ≤ 100k, price > 0, known symbol)               | `SessionHub`            | garbage reaching the engine            |
| Tick budget ends the run; teardown cancels working orders        | `RunningSession`        | sessions/orders outliving their run    |

## 8. Persistence & wire surface

| Data | Where | Written by |
|---|---|---|
| Run config snapshot (seed, span, rate, budget) | `TradingSessions` row | session start |
| Portfolio spine (cash, realized P&L) | `SessionPortfolios` row | fills only (write-through) |
| Account curve (tick-stamped, deduped) | `PortfolioSnapshots` | broadcast loop, batched — **scoring/audit journal** |
| Order log / ActionLog (tick-stamped lifecycles) | `PlayerOrders` | order events, upserted |
| Live stream | `SessionTick` frames (group), `PortfolioUpdate` + `OrderUpdate` (per-user) | broadcast loop |
| Reads | `GET api/portfolios` · `/session/{id}` · `/snapshots` · `/orders` | `[Authorize]`, identity from token |

## 9. Superseded decisions (the contradictions ledger)

Older notes wrote these as open questions or as design intent — all are settled; disregard
contrary phrasing wherever it survives:

| Old idea | Status |
|---|---|
| Speed presets / `VolumeScale` / `VolatilityScale` | **Replaced 2026-07-13** by the tick-rate model (fixed activity quantum + pacing knob) |
| Replay engine / replay player UI | **Dropped from spec 2026-07-15.** Snapshots = scoring/audit journal only |
| Price-taker player fills / `MarketImpactPolicy` (impact as a per-definition choice) | **Rejected 2026-07-15.** Player impact is real, always — one book, one submit path |
| Unscoped "market path is a pure function of (seed, tick)" | **Scoped 2026-07-15:** true of the baseline / no-player world only |
| `SessionPortfolioState.TryApplyFill` as the fill API | **Replaced** by the escrow API (reserve → settle → release) |

## 10. Doc map

- [[Session Types & Bot Seeding]] — definitions/policies, PRNG + seeding, digest machinery
- [[Tick Rate & Streaming]] — horizon vs pacing, sim/broadcast split, coalescing
- Trading bot architecture (canvas) — archetype behaviours and population design
- [[Portfolios & Snapshots]] — portfolio spine, identity over websockets, snapshot journal
- [[Order Placement & Trading]] — player order lifecycle, escrow, triggers, order log
- [[Trading Chart & Price History]] — warm-up fast-track, client history cache, charts
- [[Scoring Policy & Leaderboards]] — scoring design (still unimplemented)
