---
status: DESIGN — proposed for review (not implemented)
created: 2026-07-18
related: "[[Trading bot architecture]]"
---

> [!abstract] What this is
> A **node-based bot builder**: a hands-on, visual way for players to construct their own
> trading bots without writing code, then tune, run, and (eventually) **compete** them on
> seeded scenarios. The design goal is a *sense of mastery* — you build a strategy out of
> parameterised nodes, watch it trade, and iterate.
>
> This is the **player-built** counterpart to the AI archetypes in [[Trading bot architecture]].
> Those nine archetypes are the design's own "solution set"; this note is about letting a
> player build one of their own.

# Player Bot Builder — Node Programming

---

## 1. Why (and why *not* raw Python)

The player fantasy is "program a trading bot," but literally embedding Python is the wrong
build — and node-based is the right one for **real engineering reasons**, not just friendliness:

- **Determinism is sacred here.** The whole competitive model rests on seeded, byte-identical
  runs ([[Session Types & Bot Seeding]]). Every strategy must be a **pure function** over
  `MarketView` + an injected `IRandomSource`, reading time only from `TickContext`. A node
  graph is *constrainable to exactly that by construction*; arbitrary Python is a
  nondeterminism and sandbox-escape hazard.
- **It's already the architecture.** Bots are `ITradingStrategy` behind a clean seam. The nine
  archetypes are *internally* node graphs in disguise — Momentum is literally "velocity sensor →
  compare to threshold → conviction-sized buy." A visual builder is just a **data-driven
  strategy** that interprets a serialised graph.
- **It teaches.** You learn momentum by *wiring* momentum; risk management by *placing a stop
  node*. That is the learning objective, made tactile.

> [!warning] "Python" is flavour, not implementation
> The product can keep a "code your bot" feel, but the substrate is a **visual DSL** compiled to
> a small interpreted IR — never an embedded language runtime.

---

## 2. The one hard requirement: nodes are **parameterised**

A blocks-wired-to-blocks toy is not enough. **Every node carries typed, user-defined
parameters** — the knobs are the strategy. The player's examples map straight onto real nodes:

| Player's word | Node | Its parameter(s) |
|---|---|---|
| **High / Low** | `Rolling High` / `Rolling Low` | `window` (ticks) |
| **Velocity** | `Velocity` (return over a lookback) | `lookback` (ticks) |
| **Downturn** | `Drawdown` (fall from recent peak) | `window`, optional `peakDecay` |
| **Take-profit amount** | `Take Profit` action | `percent` above entry |
| *(implied)* stop | `Stop Loss` action | `percent` below entry |

Parameters enter a node **two ways**, and both must exist:

1. **Inline params** — configured in the node's inspector panel (a number/percent/window/enum
   field). Most nodes have these. e.g. a `Velocity` node's `lookback = 8`.
2. **Parameter nodes** — a standalone value node wired into *many* sockets, so **one knob drives
   several thresholds**. e.g. a single `Aggression` knob feeds both order size and entry
   sensitivity. This is where mastery lives.

### 2.1 Node anatomy

```
        ┌───────────────────────────┐
 in ───►│  VELOCITY                 │
 (price)│  ── params ──             │───► out (number, a return in [-1,1])
        │  lookback:  [ 8 ]  ticks  │
        │  ▸ expose as knob  ☑      │
        └───────────────────────────┘
```

- **Typed sockets.** `Price`, `Number`, `Percent`, `Boolean`, `Side`, `Signal`. You cannot wire
  a price into a boolean — the editor refuses, which teaches correctness for free.
- **Typed params** with `min / max / step / default` so numeric ones render as **sliders** (the
  tuning feel), percents as `%` fields, windows as integer steppers, sides as a Buy/Sell toggle.
- **Exposed knobs.** Any param can be **promoted to the bot's top-level control panel**, so a
  finished bot is tuneable *without* opening the graph — this is exactly what you tweak between
  competition attempts (the equivalent of editing `EntryThresholdReturn` in
  `MomentumStrategy`, but as a slider).

---

## 3. Core abstraction — a bot is a pure graph evaluated each tick

The graph compiles to one function, evaluated once per `Decide`:

```
GraphStrategy.Decide(MarketView view, TickContext ctx)  →  OrderIntent?
```

`GraphStrategy : ITradingStrategy` — it slots into the **existing seam with zero engine
changes**. Per tick the interpreter:

1. Reads **sensor nodes** from `MarketView` (last/bid/ask, anchor, recent prices, imbalance,
   depth, shock) and **account nodes** from the bot's own position/cash state.
2. Evaluates **logic/math** nodes over sensors + parameters.
3. Updates **memory nodes** (the registers that make a strategy stateful across ticks — entry
   price, running peak, "am I in a position").
4. Fires the **highest-priority rule whose condition is true**, emitting one `OrderIntent`
   (or `null` = hold), just like every archetype returns today.

> [!note] Statefulness is a first-class node, not a hack
> `ITradingStrategy` impls already hold private state (`LeveragedLongStrategy` remembers
> `m_EntryPrice` / `m_StopPrice`). **Memory nodes** give the player the same power in the
> graph, and the interpreter owns one state bag per bot instance — so determinism is preserved.

---

## 4. The node catalogue

### 4.1 Market sensors (read `MarketView`)

| Node | Output | Params | Backed by |
|---|---|---|---|
| `Last Price` | Price | — | `LastTradedPrice` |
| `Best Bid` / `Best Ask` | Price | — | `BestBidPrice` / `BestAskPrice` |
| `Spread` | Number | — | ask − bid |
| `Fair Value` | Price | — | `AnchorPrice` (the valuation anchor) |
| `Rolling High` / `Rolling Low` | Price | `window` | `RecentPrices` |
| `Velocity` | Number (return) | `lookback` | `RecentPrices` — same math as Momentum |
| `Moving Average` | Price | `window` | `RecentPrices` |
| `Drawdown` (downturn) | Percent | `window` | fall from window peak |
| `Order Flow` | Number [−1,1] | `smoothing?` | `BuySellImbalance` |
| `Depth` | Number | `side` | `VisibleBidDepth` / `VisibleAskDepth` |
| `News Signal` | Signal | — | `ActiveShock` → direction / magnitude / freshness |

### 4.2 Account / position sensors (the bot's own state)

| Node | Output | Notes |
|---|---|---|
| `Position Size` | Number | current holding in this instrument |
| `Entry Price` | Price | avg cost of the open position |
| `Unrealised P&L` | Percent | vs entry — feeds Take Profit / Stop |
| `Buying Power` | Number | cash available (escrow-aware) |
| `Time In Trade` | Number | ticks since entry |

### 4.3 Parameters & constants

| Node | Output | Params |
|---|---|---|
| `Number` / `Percent` / `Window` | matching | `value`, `min`, `max`, `step`, `expose?` |
| `Knob` (named parameter) | Number | a promoted, reusable value driving many sockets |

### 4.4 Logic & math

`Compare (> < = ≥ ≤)`, `Crosses Above` / `Crosses Below` (edge detector over two series),
`AND` / `OR` / `NOT`, `Add/Sub/Mul/Div`, `Abs`, `Clamp`, `Min` / `Max`, `Between`.

### 4.5 Memory / state (across ticks)

| Node | Behaviour |
|---|---|
| `Latch` | remembers a value once set until reset (entry price, stop level) |
| `Peak` / `Trough` | running max/min since a reset condition |
| `Flag` | boolean that stays set until cleared (e.g. "position open") |
| `Counter` | increments per tick while a condition holds |

### 4.6 Actions (emit the `OrderIntent`)

| Node | Params | Maps to |
|---|---|---|
| `Buy` | `sizing` (fixed qty · % of buying power · conviction×sensor), `cap` | marketable buy |
| `Sell` | `sizing` | marketable sell |
| `Stop Loss` | `percent` below entry | forced exit rule |
| `Take Profit` | `percent` above entry | calm exit rule |
| `Close Position` | — | flatten at market |
| `Hold` | — | explicit no-op (`null`) |

### 4.7 Rules & priority

A **Rule** binds a `Boolean` condition to an `Action`, with an ordering. The interpreter fires
the first satisfied rule top-to-bottom — this reproduces `LeveragedLongStrategy`'s "check stop,
then target, then entry" precedence exactly.

---

## 5. Worked examples (rebuilding two archetypes)

### 5.1 Momentum (amplifier)

```
Velocity(lookback ⟵ Knob"Lookback"=8) ─┐
                                        ├─► Compare  >  Knob"Entry %"=0.15% ──► Rule① Buy
                                        └─► Compare  <  −Knob"Entry %"       ──► Rule② Sell
Buy/Sell sizing: conviction = clamp(|Velocity| / Entry%, 1, Knob"Conviction"=3) × base
```

Exposed knobs: **Lookback**, **Entry %**, **Conviction cap** — i.e. the three constants in
`MomentumStrategy`, now sliders.

### 5.2 Leveraged long (risk / cascade)

```
Flag"InTrade" == false  AND  (random gate)      ──► Rule① Buy  (size = Knob"Entry Size"=40)
                                                     └ Latch EntryPrice, set Flag"InTrade"
Unrealised P&L ≤ −Knob"Stop %"=3%               ──► Rule② Close Position  (the cascade)
Unrealised P&L ≥ +Knob"Take Profit %"=10%       ──► Rule③ Close Position
```

Exposed knobs: **Entry Size**, **Stop %**, **Take Profit %** — the tunable constants of
`LeveragedLongStrategy`, and precisely the "take-profit amounts etc." the player asked for.

> These two show the model is expressive enough to reproduce the *real* archetypes — so a
> player's bot competes on equal footing with the house bots, and the archetypes double as
> unlockable **templates** to start from and dissect.

---

## 6. Evaluation & determinism

- **Pure & seeded.** The interpreter reads only `MarketView`, the bot's own state bag, its
  parameters, and the injected `IRandomSource` (for any `random gate` node). No wall clock, no
  I/O — it satisfies the same determinism contract every archetype already signs
  ([[Session Types & Bot Seeding]] §5).
- **Tick-based.** All windows/lookbacks are in **ticks**, never seconds, so a bot behaves
  identically at any tick rate ([[Tick Rate & Streaming]]).
- **Anti-cheat by re-derivation.** A submitted bot is *data*; its run is reproducible from
  `seed + graph + ActionLog`, so the server can re-derive the score exactly — the mechanism
  [[Scoring Policy & Leaderboards]] already designs. Graphs are **content-hashed** (like the
  news catalogue hash) so editing a bot forks its leaderboard entry rather than corrupting it.

---

## 7. Persistence & where it lives

| Piece | Home |
|---|---|
| `BotGraph` entity (owner, name, **IR JSON**, version, content hash) | Domain + DB |
| Graph IR → interpreter | `Application/Simulation/Graph/` (new), `GraphStrategy : ITradingStrategy` |
| Node catalogue (schema: sockets, params, defaults) | shared contract, drives editor + interpreter |
| Editor | frontend (React Flow or Rete.js) |

The IR is a small typed JSON: `{ nodes:[{id,type,params}], edges:[{from,fromSocket,to,toSocket}],
rules:[{condition,action,order}], exposed:[paramRefs] }`. One schema, authored by the catalogue,
consumed by both the editor (for validation) and the C# interpreter (for execution).

---

## 8. Frontend

- **Canvas** (React Flow / Rete.js) themed per [[Style Guide]] — teal accents, dashed
  connectors, the handwritten brand font on node titles.
- **Inspector panel** per selected node: typed param fields, sliders for `min/max` numbers,
  the "▸ expose as knob" checkbox.
- **Tuning panel**: all exposed knobs of the whole bot in one place — the between-attempts
  control surface.
- **Live validation**: type-checked sockets, "no action reachable" / "unbound knob" warnings,
  cycle detection (memory nodes are the *only* legal feedback).
- **Dry-run**: run the bot against a free-play seed and watch its equity curve + order log
  before committing to a competition.

---

## 9. Product scope & the mastery progression

A three-rung ladder, each rung a shippable milestone:

1. **Tune a template.** Start from an archetype (Momentum, Leveraged Long…), adjust its exposed
   knobs, run it. Teaches the knobs without the blank canvas.
2. **Build from scratch.** Full node canvas, dry-run on free play. The "manager/programmer"
   fantasy — you build it and watch it trade *your* portfolio (reuses the existing player-order
   machinery in [[Order Placement & Trading]]; the bot is just an automated order source).
3. **Bot arena (the competitive endgame).** Submit your graph to a **seeded scenario**; it's
   scored deterministically and ranked on a leaderboard — Screeps/CodinGame for markets. Puzzle
   challenges ("survive the seed-X crash," "beat the house Momentum bot") give it a spine.

> [!note] Recommended first target
> **Solo arena** — your bot vs the seeded *baseline* market — is the simplest fair scoring and
> reuses everything already built. A **multi-bot league** (many players' bots in one book) is
> reproducible per matchup `(seed + the set of graphs)` but is a bigger step; leave the door open.

### Doors left open
Co-pilot (bot trades alongside your manual moves) · shared/multiplayer leagues · a bot
marketplace (share & remix graphs) · richer node packs (options, pairs, sector baskets).

---

## 10. Open questions for review

1. **Scope to commit to first** — tune-a-template, build-from-scratch, or straight to solo
   arena? (I'd sequence them 1 → 2 → 3.)
2. **Editor library** — React Flow (React-native, lighter) vs Rete.js (purpose-built dataflow
   engine, heavier). Recommend React Flow given the existing Vite/React stack.
3. **How much of a bot may automate** — advisory signals only, or full order authority over the
   player's portfolio? Affects whether a bot can trade *and* a human trade the same account.
4. **Node-pack v1 surface** — is the §4 catalogue the right minimum, or trim further for a first
   cut (e.g. defer `Depth` / `Order Flow`)?
5. **Randomness in player bots** — allow a `random gate` node at all? It's needed to reproduce
   some archetypes but adds a knob players may not understand. (Determinism holds either way.)
