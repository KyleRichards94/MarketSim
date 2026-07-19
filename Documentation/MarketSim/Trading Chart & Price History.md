---
status: IMPLEMENTED 2026-07-13 · trade-smear presentation layer added 2026-07-19 (§6)
created: 2026-07-13
updated: 2026-07-19
related: "[[Tick Rate & Streaming]]"
---

# Trading Chart & Price History

Any grid card now clicks open into a **full trading modal**: a large historic chart with
timeframe selection, the live order book + trade feed, and a placeholder buy/sell ticket.
The hub only ever streams the live edge (see [[Tick Rate & Streaming]]), so the past has to be
remembered somewhere — and for now that memory is a **client-side, all-TypeScript price history
cache**, one per session, rebuilt fresh on every join.

Sessions also no longer open cold: a **server-side warm-up** (§5) fast-tracks the first 500
ticks before the market is served, so every chart is pre-seeded at the opening bell and the
pre-game data is **verifiably identical** for every run of a seed.

---

## 1. The cache — `lib/market/PriceHistoryCache.ts`

Every received `SessionTick` frame is flattened into one bucket-shaped OHLCV sample per
instrument, then fanned out to a ladder of layers:

| Layer | Width | Retention | Role |
|---|---|---|---|
| Raw queue | 1 frame | **256 samples** (rolling) | Finest view; card sparklines |
| Consolidation | 10 ticks | 512 buckets (rolling) | Short windows |
| Consolidation | 15 ticks | 512 buckets (rolling) | Mid windows |
| Consolidation | 20 ticks | 512 buckets (rolling) | Mid windows |
| Consolidation | **50 ticks** | **unbounded** | **The lifetime record** |

Everything is the same shape (`PriceBucket`: tick span, sim time, OHLC, volume) and every
aggregation path goes through one `foldInto` fold — sealing a forming bucket, merging buckets
N:1 for display, and building the per-frame sample are all the same operation.

Sizing sanity check: a 15-minute session at the 25ms floor ≈ **36,000 engine ticks** → ~720
lifetime buckets per instrument. Twelve instruments, all layers included, is well under a
megabyte — the "keep the per-session cache low" goal costs nothing at these scales.

Two details make the samples honest:

- **Frames coalesce engine ticks** (`ticksCovered`), so a sample's tick span is the frame's,
  not 1 — bucket boundaries are tick-indexed, not frame-indexed.
- **High/low mine the frame's trade prints**, not just `lastPrice`, so intra-frame travel
  survives coalescing. The frame's trades also feed a rolling **40-print trade feed** per
  instrument for the modal.

### Self-calibrating time model

Timeframes are **sim-time windows**, but the cache is tick-based. The bridge is
`SimSpanPerTickSeconds` — which the client never has to be told: consecutive frames' `simTime`
delta over the ticks they cover gives it away. The cache learns it from the stream, so no API
plumbing was needed and it holds for every game-type (1 s/tick sprints through 1 day/tick
portfolio sessions).

### Resolution selection

`chartSeries(symbol, timeframe)` resolves a window to a drawable series:

1. Convert the window to ticks: `windowTicks = simSeconds / simSecondsPerTick`
   (`Life` = everything so far).
2. Walk the ladder **finest-first** (raw → 10 → 15 → 20 → 50) and pick the first layer that
   still **covers the window** with **≤ 256 points**.
3. If nothing qualifies (huge windows), fall back to the lifetime layer and **merge adjacent
   buckets N:1** down to ≤ 256 points.
4. Slice to the window. The returned `ticksPerBucket` is the *effective* width after any
   merging, and the modal captions it (`10 tick/candle`) so the resolution is never a mystery.

Early in a session the coverage demand is clamped to what actually exists, so the raw layer
serves everything until history outgrows it — you can watch the selector climb the ladder as
the session ages.

---

## 2. Ownership & data flow

```
SignalR "SessionLoadProgress" ─► loading bar (SessionLoadingPanel)
SignalR "SessionWarmup" ───────► cache.seedWarmup(payload)   ← opens the tick gate
SignalR "SessionTick"
        │  (dropped until the warm-up has seeded — ordering gate)
useSessionStream ── owns one SessionHistoryCache per session
        │               (cache.appendFrame(frame), then setTick → re-render)
        ▼
Experimental (dashboard)
   ├── InstrumentCard ·· cache.recentPrices / cache.recentBuckets(10-tick)
   │        └─ click ──► TradingChartModal
   │                        ├── chart ······ cache.chartSeries(symbol, timeframe)
   │                        ├── OrderBookPanel ·· live frame bids/asks + cache.recentTrades
   │                        └── TradeTicketPanel · placeholder (disabled buy/sell)
```

The cache is **mutated in place** as frames arrive; the `tick` state update that follows each
fold is what triggers consumers to re-read it. The modal reads its instrument off the **live
frame** each render, so price, book, ticket and shock badge all stay live while it's open.

---

## 3. The components — `components/trading/` + shared `ui/`

New, and deliberately DRY:

- **`TradingChartModal`** — the composition: header (symbol/price/window change/shock),
  timeframe + chart-mode pills, chart, window stats, book, ticket. Esc/backdrop closes.
- **`OrderBookPanel`** — top-8 depth ladders side by side, depth bars scaled on one shared
  max and growing outward from the spread; rolling trade feed underneath.
- **`TradeTicketPanel`** — qty + market buy-at-ask / sell-at-bid, **disabled** until the
  portfolio/order service exists. Real layout now = handler swap later, not a redesign.

Refactors that keep one implementation of everything:

- **`CandlestickChart` now consumes pre-built candles** — bucketing lives only in the cache
  (the component's old private bucketing is gone). Cards and modal share the renderer; only
  height differs. `Sparkline` likewise serves both line views.
- **`PillGroup<T>`** — one generic segmented control behind the chart-mode toggle *and* the
  timeframe row (the old bespoke `ChartModeToggle` is gone).
- **`ShockBadge`** extracted to `ui/` — shared by cards and the modal header.
- Card candle mode now draws from the cache's **10-tick layer** instead of re-bucketing
  sparkline frames — truer candles, same code path as the modal.

---

## 4. Decisions & deferred work

- **Client-side only, by design.** Endpoints serving history snapshots per session ID were
  considered and parked: they'd sit awkwardly beside a purely streamed market, and every
  client hears every frame anyway. The cost is accepted honestly — **join late, and live
  history starts at your join** (though every joiner still receives the warm-up, §5). When
  full late-join backfill matters, the same `PriceBucket` shape can be served from a
  server-side ring and merged in under the cache's public API without touching the components.
- Buy/sell buttons stay disabled until the portfolio service lands ([[Extend user functionality]]).
- The shock badge in the modal header still shows the compact pill — the full article view
  (details/forecasts/expert opinions are already on the wire) remains the news Phase 3 item.
- `tsconfig.app.json` dropped the deprecated `baseUrl` (TS 6), which un-broke `tsc -b`; two
  latent errors it had been hiding (an unused import, a `React.FromEvent` typo) were fixed.

---

## 5. The pre-game warm-up — `LoadSessionService`

A session must begin with **verifiably identical pre-game data per game**, and charts should
be full at the opening bell — not building from a flat line. So before the market is served,
the server **fast-tracks 500 ticks** through the same engine:

```
first JoinSession
   └─► build SessionMarket ─► LoadSessionService.LoadAsync (Step() x500, CPU-speed)
            │                        │
            │   "SessionLoadProgress" beats to the group (7 themed stages:
            │   "Waking the bot trading desks…" → "Ringing the opening bell…")
            ▼
       SessionWarmupView  ──► "SessionWarmup" to EVERY joiner (first or late)
            │
            └─► THEN the sim + broadcast loops start — market open is tick 501
```

- **`LoadSessionService`** (`Application/Simulation/Loading/`) steps the market, reduces each
  tick to per-instrument OHLCV samples (**parallel arrays** on the wire — ~500×12 samples ship
  once, on join), and chains every tick through the same `TickDigest` the golden-master tests
  pin. **Same seed ⇒ same digest** — that's the verifiable-identity mechanism; the UI surfaces
  it as the `scenario b0aae1d4` chip in the dashboard footer (full digest on hover).
- The warm-up market path is a pure function of (seed, span, tick index) — it runs pre-open,
  before any player can trade, so the scoped determinism guarantee ([[Core Simulation]] §6)
  holds trivially here: the warm-up is just the first 500 ticks of the one timeline, stepped
  without pacing. The small stage-pacing delay (150 ms/beat, so the loading bar reads well)
  is wall-time only and can never touch the engine.
- `RunningSession` (hub) holds a `TaskCompletionSource<SessionWarmupView>`; joins await it, so
  a **late joiner** gets the identical warm-up payload instantly, long after market open.
- **Client**: `cache.seedWarmup(payload)` folds each warm-up tick through the exact same
  ingestion path as live frames (`appendSample`), then live frames continue the tick count —
  seeded and streamed history are indistinguishable to every chart. The stream hook **gates
  live ticks until the warm-up has seeded** (frames are strictly newer, so a stray early frame
  must not fold first), and shows `SessionLoadingPanel` — the progress bar with the server's
  stage callouts — until then.
- Warm-up shocks are real shocks: news that fires during the fast-track leaves its mark on the
  pre-game chart, and one still in force at tick 500 is simply live at the open — history with
  a story, by design.

---

## 6. The trade smear — presentation between frames (2026-07-19)

Outcome of the pacing feasibility work: at slow tick rates a frame carries one whole engine
tick, so the tape and the newest candle used to "chunk" — a burst, then silence. The smear
spreads each frame's prints across the wall-clock interval to the next frame, so trading
*looks* continuous at any pacing: **volume per second falls with the tick rate, the visual
frequency doesn't**. Strictly presentation — the market path, the cache, and the digests are
untouched, which is what makes it legal for seeded runs.

The layer, inside-out (`lib/market/` + `hooks/`):

| Module | Role |
|---|---|
| `TradeSmear.ts` | Pure scheduling state, no React/timers. `TradeSmearBuffer` per instrument (rolling revealed tape + the frame's unrevealed remainder — prints can be delayed, never dropped); `SessionTradeSmear` advances every buffer on one shared batch clock (≤10 batches/frame, ≥120ms apart) so the grid re-renders a handful of times per frame, never per print. Instant-reveals below 200ms frames. |
| `SmearChartOverlay.ts` | Pure copy-time functions that re-shape only a series' **last bucket**: close walks the revealed prints (anchored at the previous frame's price — no backward jump), volume grows print by print, high/low stay raw (a max can't be un-merged; the wick may land a beat early — accepted tell). Returns input unchanged once the frame is `complete`, so a finished tick is byte-identical to the raw chart. |
| `useSessionSmear.ts` | The React face: owns the timers, bumps a version per batch (the re-render signal). |
| `SmearedMarketView.ts` | **The read model UI components actually consume**: wraps `SessionHistoryCache` + the smear and applies the overlay at query time (`tape`, `chartSeries`, `recentPrices`, `recentBuckets`, `lastPrice`). Components never wire history + overlay themselves. |

Consumers: the modal chart/tape/price, card sparklines, card candles, and card price readouts
all read `SmearedMarketView`; `PriceHistoryCache` and the chart components (`CandlestickChart`,
`Sparkline`) are untouched and still consume raw shapes. Shared wire constants
(`MIN_BROADCAST_INTERVAL_MS`, `RECENT_TRADE_CAPACITY`) live in `MarketStreamConstants.ts`.

Interaction to remember for TurnBased waves ([[News Delivery Modes]] §10): the smear is
frame-driven, so a wave freeze naturally stills the tape — ship the boundary frame *before*
the freeze and the wave's tick smears out while the player reads.
