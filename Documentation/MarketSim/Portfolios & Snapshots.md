---
status: IMPLEMENTED 2026-07-15 (portfolio spine; order placement shipped same day — see [[Order Placement & Trading]])
created: 2026-07-15
related: "[[Tick Rate & Streaming]]"
---

> [!note] Spec correction (2026-07-15, order-placement session) — note renamed from
> "Portfolios & Replay". **Replays were dropped from the spec** — snapshots are a
> scoring/audit journal, not a replay reel. And the determinism guarantee is scoped: a
> seeded run is identical **only while no player trades**; players act in the same order
> book as the bots and legitimately perturb the run. Canonical current description:
> [[Core Simulation]]; player trading: [[Order Placement & Trading]].

# Portfolios & Snapshots

The first slice of player trading: every authenticated user gets **one portfolio per session**,
valued live against the market they're watching, streamed to them in real time, and journaled
as **tick-stamped snapshots** — the account curve that scoring and audit stand on. Order
placement, order logs, and stop-loss/take-profit build on this spine (since shipped —
[[Order Placement & Trading]]).

---

## 1. The shape: one account, three representations

| Representation                          | Lives                  | Holds                                                                        | Why it exists                                                                                                                                                                       |
| --------------------------------------- | ---------------------- | ---------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **`SessionPortfolio`** (DB row)         | forever                | cash, realized P&L, starting cash                                            | The persisted spine. Only order **fills** will ever mutate it — market moves never touch the DB.                                                                                    |
| **`SessionPortfolioState`** (in-memory) | while the session runs | cash + open positions + realized P&L, under one lock                         | The live working copy in the hub's `RunningSession`. Marked-to-market every broadcast frame; fills settle into it on the sim thread (escrow model — [[Order Placement & Trading]]). |
| **`PortfolioSnapshot`** (DB rows)       | forever                | the full account at one `TickIndex` (cash, equity, realized, positions JSON) | The **snapshot journal** (scoring/audit) — see §4.                                                                                                                                  |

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
- **Watching is free**: the portfolio itself is an *observer* — it holds no random stream, so
  merely registering/watching can never move a challenge digest. (What DOES perturb the run
  is trading — deliberately so; see [[Core Simulation]] §6 for the scoped guarantee.)
- The tick index rides the existing pending-ticks lock, so a frame always knows exactly which
  tick it ends on; the opening frame is now captured *before* the loops start (which also
  removed a latent race between `Market.Snapshot()` and the first `Step()`).

## 4. The snapshot journal: tick-based account frames (scoring/audit)

A `PortfolioSnapshot` is one tick-stamped account frame: `(TickIndex, SimTime, CapturedAt,
Cash, Equity, RealizedPnL, PositionsJson)`.

- **`TickIndex` pins each frame to the session timeline** — the same axis the `PlayerOrders`
  ActionLog uses, so scoring can line the equity curve up against the orders that produced
  it, and anti-cheat re-derivation can check both against a headless re-run.
- **`SimTime`** places the frame on the simulated calendar, **`CapturedAt`** (wall clock)
  records when it really streamed.
- **Cadence = broadcast frames, deduped.** A snapshot is journaled only when
  `(Cash, Equity, RealizedPnL)` changed since the last journaled one: an idle all-cash account
  costs exactly **one row** per session; a position-holding account changes nearly every frame
  and journals at frame cadence (≤10/s), which is precisely the resolution the user watched.
- **Batched writes**: snapshots buffer in the `RunningSession` and flush ≥25 rows or ≥5s,
  force-flushed on session end (tick budget) and on last-subscriber teardown — no DB round
  trip per frame.
- **`PositionsJson`** keeps the open positions schemaless (`[{symbol, quantity, averageCost,
  markPrice, unrealizedPnL}]`, wire-cased) so journaled payloads parse exactly like live
  `PortfolioUpdate` ones. A relational position table can come later if querying inside
  positions ever matters.

## 5. Read surface (all `[Authorize]`, identity from the token — never the route)

| Endpoint | Returns |
|---|---|
| `GET api/portfolios` | Portfolio history across sessions, newest first, incl. definition name + last journaled equity/tick |
| `GET api/portfolios/session/{sessionId}` | The persisted spine of my portfolio in that session |
| `GET api/portfolios/session/{sessionId}/snapshots` | The full account curve in tick order |
| `GET api/portfolios/session/{sessionId}/orders` | The tick-stamped order log ([[Order Placement & Trading]]) |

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
  cash / unrealized / realized / session P&L rows, open positions list, and (since order
  placement) the working-orders panel.

## 7. The account arithmetic (the escrow API)

`SessionPortfolioState` settles fills through reserve → settle → release
(`TryReserveCash`/`TryReserveShares` at placement, `ApplyReservedBuyFill`/
`ApplyReservedSellFill` on fills, release on cancel), because orders resting in the shared
book can fill many ticks after placement — validation must happen, and value must be set
aside, up front. Pinned by `SessionPortfolioStateTests`:

- **Buys** blend average cost and spend cash — escrowed at the limit price, surplus refunded
  when fills print better.
- **Sells** bank `(price − avgCost) × qty` as realized P&L from escrowed shares
  (**long-only** for now — shorts/margin are a later design conversation).
- Reserve failures reject the order *before* anything reaches the book.

## 8. Verified 2026-07-15

- Backend + frontend build; all 8 tests green (4 determinism incl. golden master — digests
  untouched — + 4 new portfolio tests).
- Live run: sidebar streams equity at tick cadence for the logged-in dev admin; DB shows one
  `SessionPortfolios` row and exactly **one** deduped snapshot (all-cash session); all three
  endpoints return correct payloads; anonymous gets 401.

## 9. Still open

The trading feature itself (order placement, order log, stop-loss/take-profit, portfolio
write-through) shipped 2026-07-15 — [[Order Placement & Trading]]. What remains:

- **Per-definition starting cash** (`StartingCash` as a `SessionDefinition` knob).
- **Scoring policy for ranked runs** — [[Scoring Policy & Leaderboards]] (design only).
