---
status: IMPLEMENTED 2026-07-15 (portfolio spine; order placement shipped same day — see [[Order Placement & Trading]])
created: 2026-07-15
related: "[[Tick Rate & Streaming]]"
---

> [!note] Spec correction (2026-07-15, order-placement session)
> **Replays were dropped from the spec** — snapshots remain a scoring/audit journal, not a
> replay reel. And the determinism guarantee is scoped: a seeded run is identical **only
> while no player trades**; players act in the same order book as the bots and legitimately
> perturb the run ([[Order Placement & Trading]]). Replay-flavoured claims below are
> historical context.

# Portfolios & Replay

The first slice of player trading: every authenticated user gets **one portfolio per session**,
valued live against the market they're watching, streamed to them in real time, and journaled
as **tick-stamped snapshots** so a session can later be replayed with prices and account in
lockstep. Order placement, order logs, and stop-loss/take-profit build on this spine next.

---

## 1. The shape: one account, three representations

| Representation | Lives | Holds | Why it exists |
|---|---|---|---|
| **`SessionPortfolio`** (DB row) | forever | cash, realized P&L, starting cash | The persisted spine. Only order **fills** will ever mutate it — market moves never touch the DB. |
| **`SessionPortfolioState`** (in-memory) | while the session runs | cash + open positions + realized P&L, under one lock | The live working copy in the hub's `RunningSession`. Marked-to-market every broadcast frame; fills (next feature) mutate it from hub threads. |
| **`PortfolioSnapshot`** (DB rows) | forever | the full account at one `TickIndex` (cash, equity, realized, positions JSON) | The **replay journal** — see §4. |

**Invariant: 1 user × 1 session = 1 portfolio**, enforced by a unique `(SessionID, UserID)`
index. Racing joiners both `GetOrCreate`; the index picks the winner and the loser reads the
winner's row back.

Unrealized P&L and equity are **never stored on the portfolio row** — they are functions of
the live market and belong to the stream and the journal.

Everyone opens with a flat **$100,000** (`PortfolioDefaults.StartingCash`) so seeded-challenge
leaderboards compare like with like. Making bankroll a per-`SessionDefinition` knob is the
obvious next step.

## 2. Identity: how a hub connection becomes "you"

The JWT already authenticated HTTP, but websockets can't carry an `Authorization` header. So:

- Client: `accessTokenFactory` on the SignalR connection → token rides as `?access_token=`.
- Server: `JwtBearerEvents.OnMessageReceived` lifts that query param into the bearer pipeline
  **for `/hubs` paths only** (Program.cs).
- The JWT's `sub` (= UserName) maps to `NameIdentifier`, which is SignalR's default
  `Context.UserIdentifier` — so `Clients.User(...)` addresses **all of a user's connections**,
  surviving reconnects without any connection bookkeeping.

**Spectator mode**: the hub stays anonymous-joinable. No identity (or a token naming a deleted
user) = watch the market, no account, no portfolio stream. The sidebar simply doesn't render.

## 3. Real-time feedback: the portfolio piggybacks the broadcast loop

Per [[Tick Rate & Streaming]], the hub already ships one coalesced frame per ≥100ms. The
portfolio work rides that exact cadence — after each `SessionTick` frame ships, every
registered account is marked against **that frame's prices** and sent to its owner:

```
BROADCAST LOOP  … send SessionTick frame (group)
                → for each registered portfolio:
                      MarkToMarket(frame, frameTickIndex)
                      send "PortfolioUpdate" → Clients.User(owner)   ← per-user, not group
                      journal snapshot if changed
                → flush journal when batch ≥ 25 rows or ≥ 5s old
```

Design consequences, all deliberate:
- **The user sees their equity move against the same prices on their charts** — the update is
  derived from the shipped frame, not a parallel market read.
- **Bounded egress**: portfolio traffic is ≤1 small message per frame per user, inheriting the
  broadcast loop's coalescing guarantees. Cranking the tick rate can't multiply it.
- **Determinism untouched**: the portfolio is a pure *observer*. It holds no random stream and
  feeds nothing back into the engine, so registering a portfolio can never move a challenge
  digest. (The `TickIndex` needed for stamping is a new read-only property on `SessionMarket`;
  `SessionTick` — the thing the digest fingerprints — is unchanged.)
- The tick index rides the existing pending-ticks lock, so a frame always knows exactly which
  tick it ends on; the opening frame is now captured *before* the loops start (which also
  removed a latent race between `Market.Snapshot()` and the first `Step()`).

## 4. The replay journal: tick-based snapshots

A `PortfolioSnapshot` is one frame of a future replay: `(TickIndex, SimTime, CapturedAt, Cash,
Equity, RealizedPnL, PositionsJson)`.

- **`TickIndex` is the replay key.** The market path is a pure function of
  `(seed, span, tick index)` — so re-running the session's seed and stepping to `TickIndex`
  reproduces the exact market each snapshot was marked against. A replay renders the seeded
  market and steps the portfolio frames alongside it; nothing about the market itself needs
  storing.
- **`SimTime`** places the frame on the simulated calendar, **`CapturedAt`** (wall clock)
  records when it really streamed — enough to reconstruct playback pacing.
- **Cadence = broadcast frames, deduped.** A snapshot is journaled only when
  `(Cash, Equity, RealizedPnL)` changed since the last journaled one: an idle all-cash account
  costs exactly **one row** per session; a position-holding account changes nearly every frame
  and journals at frame cadence (≤10/s), which is precisely the resolution the user watched.
- **Batched writes**: snapshots buffer in the `RunningSession` and flush ≥25 rows or ≥5s,
  force-flushed on session end (tick budget) and on last-subscriber teardown — no DB round
  trip per frame.
- **`PositionsJson`** keeps the open positions schemaless (`[{symbol, quantity, averageCost,
  markPrice, unrealizedPnL}]`, wire-cased) so replay payloads parse exactly like live
  `PortfolioUpdate` ones. A relational position table can come later if querying inside
  positions ever matters.

## 5. Read surface (all `[Authorize]`, identity from the token — never the route)

| Endpoint | Returns |
|---|---|
| `GET api/portfolios` | Portfolio history across sessions, newest first, incl. definition name + last journaled equity/tick |
| `GET api/portfolios/session/{sessionId}` | The persisted spine of my portfolio in that session |
| `GET api/portfolios/session/{sessionId}/snapshots` | The full replay reel in tick order |

Interactors resolve `sub` → user via `IUserRepository`; a user can only ever address their own
portfolio. Anonymous = 401 (verified).

Persistence note: interactors use the scoped `ISessionPortfolioRepository`, but the broadcast
loop outlives any request scope — so journaling goes through a **singleton**
`IPortfolioSnapshotWriter` that opens its own unit-of-work per batch.

## 6. Frontend

- `useSessionStream` now also exposes `portfolio` (from `"PortfolioUpdate"`) and a rolling
  `equitySeries` (client-side, last 240 marks), and attaches the access token to the hub URL.
- **`PortfolioSidebar`** — right-aligned, sticky, 300px — renders on the Experimental trading
  screen only when a portfolio arrives: equity + session % change, equity sparkline,
  cash / unrealized / realized / session P&L rows, open positions list (empty-state hint until
  order placement lands).

## 7. The account arithmetic (ready for order placement)

`SessionPortfolioState.TryApplyFill` already implements the fill math the order feature will
call, covered by unit tests (`SessionPortfolioStateTests`):
- **Buys** blend average cost and spend cash; rejected if cost > free cash.
- **Sells** bank `(price − avgCost) × qty` as realized P&L; rejected beyond held quantity
  (**long-only** for now — shorts/margin are a later design conversation).
- Rejections return `false` so order placement can refuse *before* anything reaches the book.

## 8. Verified 2026-07-15

- Backend + frontend build; all 8 tests green (4 determinism incl. golden master — digests
  untouched — + 4 new portfolio tests).
- Live run: sidebar streams equity at tick cadence for the logged-in dev admin; DB shows one
  `SessionPortfolios` row and exactly **one** deduped snapshot (all-cash session); all three
  endpoints return correct payloads; anonymous gets 401.

## 9. Still open (the rest of the trading feature)

- ~~**Order placement**~~ — DONE 2026-07-15: real market impact, players share the bots'
  books (the price-taker option was rejected as spec drift) — [[Order Placement & Trading]].
- ~~**Order log / order tracking**~~ — DONE: `PlayerOrders` rows, tick-stamped (the
  anti-cheat `ActionLog` from [[Scoring Policy & Leaderboards]]).
- ~~**Stop-loss / take-profit**~~ — DONE: armed server-side triggers, fired through the
  shared book. `TryApplyFill` was superseded by the escrow model (reserve → settle).
- ~~Replay player UI~~ — dropped from spec (snapshots stay as the scoring/audit journal).
- ~~Portfolio row updates on fills~~ — DONE (write-through in the order journal batch).
- Per-definition starting cash; ranked scoring policy for player-perturbed runs.
