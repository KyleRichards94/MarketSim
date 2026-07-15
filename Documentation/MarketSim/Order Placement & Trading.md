---
status: IMPLEMENTED 2026-07-15
created: 2026-07-15
related: "[[Portfolios & Replay]]"
---

# Order Placement & Trading

Players now trade **in** the market, not beside it: every player order goes through the same
`OrderBook.Submit` as every bot order, into the same liquidity pool. Player orders consume
depth, rest as passive levels, get hit by bots, and move price. This is the deliberate spec
decision that killed an earlier "price-taker shadow book" draft: **a seeded run is identical
only while nobody trades — the moment a player acts, the run legitimately becomes their own.**
Replay machinery is out of scope; seeds exist for scoring comparability, and the determinism
tests now pin exactly that "identical world absent player engagement" guarantee.

## 1. One tick, one flow

Player flow is a phase of the same `MarketSimulation.Step` that runs the bots:

```
SessionMarket.Step()                      (sim loop, single thread)
  └─ per instrument: MarketSimulation.Step(ctx, shock)
       1. anchor drift + anchor-pull guardrail          (unchanged)
       2. circuit-breaker band for the tick             (unchanged)
       3. PLAYER FLOW: drain queued places/cancels,
          fire due stop/take-profit triggers  ──────►  same OrderBook.Submit
       4. bots act against whatever players just did ─► same OrderBook.Submit
```

Hub threads only ever touch a `ConcurrentQueue` of commands; everything else runs on the sim
thread. An order placed between ticks is stamped with the tick it actually hit the book on —
`PlacedAtTick`, the ActionLog key from [[Scoring Policy & Leaderboards]].

Guardrails apply to everyone equally: player orders are clamped into the tick's limit-up/down
band exactly like bot orders. A "market" order is simply an aggressive limit at the band edge
— it takes what the book offers this tick and any remainder rests, same as any bot remainder.

## 2. Escrow: why fills can never bounce

A resting player order can be hit by a bot many ticks after placement, so validation at fill
time would be too late — the trade would already have printed. Placement therefore escrows
the worst case up front (`SessionPortfolioState`):

- **Buys** reserve `limit price × quantity` cash. Fills at better prices refund the
  difference per share; cancelling releases the unspent escrow.
- **Sells** reserve the shares. Fills hand them over and bank realized P&L; cancelling
  releases them.
- Escrowed cash/shares are still the player's property — equity and the streamed view count
  them; only *new* orders are limited to the free remainder.

Rejections (`Insufficient cash…`, `You do not hold enough shares…`) happen before the book is
touched, and surface on the order stream with the reason.

## 3. Order types

| Type | Behaviour |
|---|---|
| **Market** | Aggressive limit at the tick's band edge; fills now, remainder rests at the edge. |
| **Limit** | User's price (band-clamped); crossing portion fills now, rest rests until hit or cancelled. |
| **Stop-loss** | Armed sell trigger: fires when last price ≤ trigger. No escrow while armed. |
| **Take-profit** | Armed sell trigger: fires when last price ≥ trigger. No escrow while armed. |

Triggers are watched once per tick (server-side) and fire as market-style sells through the
same submit path, clamped to the shares still free — so a stop-loss and take-profit can
bracket one position; whichever fires first takes the shares, the other cancels at fire time
("position closed before the trigger fired"). Long-only throughout.

## 4. Order log = ActionLog

Every order gets exactly one `PlayerOrders` row, upserted as its lifecycle advances
(`Working → Filled | PartiallyFilled | Cancelled | Rejected`), carrying tick + sim-time +
wall-clock stamps at placement and completion, fill quantity/VWAP, and the human-readable
reason for any non-fill outcome. Teardown (session end or last subscriber leaving) sweeps
still-working orders into `Cancelled` rows — nothing is ever left claiming to be Working.

Fills also write through to the portfolio row (`Cash`, `RealizedPnL`) in the same batch, via
the singleton `IPlayerOrderWriter` (own DbContext scope per batch, like the snapshot writer).

## 5. Wire & read surface

- Hub `PlaceOrder({symbol, side, type, quantity, limitPrice?, triggerPrice?})` → returns the
  order id immediately; validation failures throw `HubException`. `CancelOrder(orderId)`.
- `"OrderUpdate"` streams to the owning user on every state advance (same per-user routing as
  `"PortfolioUpdate"`).
- `GET api/portfolios/session/{id}/orders` — the caller's tick-ordered order log.

Frontend: the trade ticket in the instrument modal is live (type pills, qty/limit/trigger
inputs, working + recent order rows with cancel); the portfolio sidebar lists working orders
across all symbols. `useSessionStream` exposes `orders`, `placeOrder`, `cancelOrder`.

## 6. Verified 2026-07-15

- 15/15 tests green: 4 determinism (golden-master digests unchanged — the no-player world is
  bit-identical), 5 portfolio escrow arithmetic, 6 end-to-end player order flows through a
  real seeded market.
- Live run (dev admin): market buy filled 100 NOVA @ 113.5393 and printed on the shared tape;
  stop-loss armed → sidebar working row → cancelled; take-profit armed and fired through the
  book (100 @ 113.26), realized P&L −27.93; DB shows all three tick-stamped order rows and
  the portfolio row write-through (cash 99,972.07 / realized −27.93); order-log endpoint
  returns the full lifecycle; no server or console errors.

## 7. Still open

- Per-definition starting cash; shorts/margin (design conversation).
- Ranked-mode scoring policy: how leaderboards compare player-perturbed runs of one seed.
- News article full view; order-log UI beyond the ticket's recent list.
