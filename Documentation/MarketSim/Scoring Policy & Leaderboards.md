---
status: mock-up / design only — NOT implemented
created: 2026-07-11
related: "[[Session Types & Bot Seeding]]"
---

# Scoring Policy & Leaderboards (mock-up)

The missing sixth step of [[Session Types & Bot Seeding]]: how a run turns into a **score**, and how scores become a **fair leaderboard**. Everything here is a design sketch — no code exists yet.

---

## 1. Where scoring sits

`ScoringPolicy` is one more policy on `SessionDefinition`, alongside Seed/Speed/Duration:

```csharp
// SessionDefinition (additions — NOT implemented)
public ScoringPolicy ScoringPolicy { get; set; }     // None | FinalEquity | ReturnPercent | RiskAdjusted | Objective
public decimal StartingCash { get; set; }            // e.g. 100_000m — same war chest for every competitor
public string? ObjectiveSpec { get; set; }           // JSON, only for Objective scoring (portal-authored later)
```

- **Free Play** → `ScoringPolicy.None` (no leaderboard, no starting-cash constraint).
- The three seeded challenges each pick a scoring model that matches their play style (§3).
- Scoring only makes sense once the player can actually trade — it lands **with the player-trading feature**, not before.

---

## 2. Scoring models

| Model | Score = | Rewards | Fits |
|---|---|---|---|
| **FinalEquity** | cash + mark-to-market of holdings at the final tick | raw profit | simplest first cut |
| **ReturnPercent** | (finalEquity − startingCash) / startingCash | profit, comparable across configs | day-trading sprints |
| **RiskAdjusted** | return ÷ max drawdown (or per-tick equity volatility) | steady hands over lucky YOLOs | portfolio games |
| **Objective** | portal-authored goals ("end with ≥ 3 sectors held", "survive the crash with ≥ 90% equity") | scenario/tutorial design | event game-types |

Notes:
- Equity is **marked to the last traded price** each tick → an equity *curve* per run, which gives drawdown/volatility for free and a nice frontend chart later.
- All models need the same inputs: the equity curve + the trade log. Score is derived, never stored as the only truth.

### Per-challenge choice (mock)

| Definition | ScoringPolicy | Why |
|---|---|---|
| Day Trader Sprint | ReturnPercent | short, fast — pure % return is the headline number |
| Intraday Rush | ReturnPercent | same, over a longer tape |
| Portfolio Master | RiskAdjusted | 2.5 sim-years — reward allocation discipline, punish drawdown |

---

## 3. Data shapes (mock)

```csharp
// One player's scored attempt at a seeded challenge. (NOT implemented)
public class ChallengeRun
{
    public Guid ID { get; set; }
    public Guid SessionID { get; set; }          // the TradingSession (has Seed + snapshot)
    public Guid DefinitionID { get; set; }
    public Guid UserID { get; set; }

    public decimal StartingCash { get; set; }
    public decimal FinalEquity { get; set; }
    public decimal MaxDrawdown { get; set; }
    public decimal Score { get; set; }           // per the definition's ScoringPolicy

    public DateTime CompletedAt { get; set; }
    public string ActionLog { get; set; }        // JSON: [(tickIndex, side, symbol, qty, price)] — the audit trail
}
```

Leaderboard = a query, not a table: `TOP n ChallengeRuns WHERE DefinitionID = X ORDER BY Score DESC` (one best row per user). Materialise later only if it gets hot.

---

## 4. Fairness & anti-cheat (ties into the seeding work)

Server-authoritative already; the seeding layer adds **auditability**:

1. Score is computed **server-side** from the run's own market — the client only ever sent orders.
2. The run row already snapshots `Seed` + definition; `ActionLog` records every player order **by tick index**.
3. A suspicious top score can be **re-derived**: re-run the seeded market headless, inject the action log at the recorded ticks, recompute the score. Mismatch = invalid row. (This is exactly the golden-master machinery pointed at a player run.)
4. The definition's `BaselineDigest` proves which market version the board was played on — catalogue edits fork the board rather than silently corrupting it (see [[Session Types & Bot Seeding]] §7).

---

## 5. Open decisions (unchanged, now scoring-flavoured)

- **Market impact for ranked** — price-taker keeps every competitor on the identical curve (max comparability); real impact is more honest but scores then include "how the market reacted to *you*". Could differ per definition via a future `MarketImpactPolicy`.
- **One attempt vs. retries** per user per challenge — retries make boards a grind-fest unless only-first-attempt or daily-rotation rules apply. Suggest: daily rotating seeds, one scored attempt each.
- **Tie-breaks** — earlier `CompletedAt` wins, or fewer trades.

## 6. Prerequisites before implementing

1. **Player trading** — user orders into the session's book (+ cash/position bookkeeping per connection). Nothing to score until this exists.
2. Equity curve tracking per run (cheap: one mark-to-market pass per tick).
3. Then: `ScoringPolicy` on the definition, `ChallengeRun` on completion, leaderboard query + endpoint.
