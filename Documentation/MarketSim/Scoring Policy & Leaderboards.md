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
- Player trading shipped 2026-07-15 ([[Order Placement & Trading]]) — scoring is now the next unimplemented layer, with every input it needs already journaled.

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
}
```

The trade log is NOT a field here: the **`PlayerOrders` table** already records every order
as a tick-stamped lifecycle row ([[Order Placement & Trading]] §4) — `ChallengeRun`
references that log via the run's portfolio rather than duplicating it.

Leaderboard = a query, not a table: `TOP n ChallengeRuns WHERE DefinitionID = X ORDER BY Score DESC` (one best row per user). Materialise later only if it gets hot.

---

## 4. Fairness & anti-cheat (ties into the seeding work)

Server-authoritative already; the seeding layer adds **auditability**:

1. Score is computed **server-side** from the run's own market — the client only ever sent orders.
2. The run row already snapshots `Seed` + definition; the **`PlayerOrders` table** records every player order **by tick index** (implemented 2026-07-15).
3. A suspicious top score can be **re-derived**: re-run the seeded market headless, inject the logged orders at their recorded ticks, recompute the score. Mismatch = invalid row. (This is exactly the golden-master machinery pointed at a player run. Since players have **real market impact**, the injected orders reproduce the same perturbed path — the engine is deterministic given seed + the tick-stamped order sequence; within-tick ordering follows the log's placement order.)
4. The definition's `BaselineDigest` proves which market version the board was played on — catalogue edits fork the board rather than silently corrupting it (see [[Session Types & Bot Seeding]] §6).

---

## 5. Open decisions

Market impact is settled (real, always — [[Core Simulation]] §6): competitors share an
identical *baseline*, and "how the market reacted to *you*" is part of the score by design.
Still open:

- **One attempt vs. retries** per user per challenge — retries make boards a grind-fest unless only-first-attempt or daily-rotation rules apply. Suggest: daily rotating seeds, one scored attempt each.
- **Tie-breaks** — earlier `CompletedAt` wins, or fewer trades.

## 6. What's left to implement

Every prerequisite is in place — player trading with the `PlayerOrders` log
([[Order Placement & Trading]]) and the equity curve via the `PortfolioSnapshots` journal
([[Portfolios & Snapshots]] §4). Remaining: `ScoringPolicy` on the definition, `ChallengeRun`
on completion, leaderboard query + endpoint.

---

## 7. Session finalization — a hard prerequisite (added 2026-07-19)

A live bug makes this non-optional (see [[Bug Manifest]]): sessions never become terminal, so
a budget-spent seeded run can be rejoined — same tape from tick 0, previous run's ending cash.
Scoring cannot exist on top of that, so finalization is step one of this feature, not a detail:

1. **Persist the ending.** When the tick budget is spent (or an explicit end verb lands),
   `SessionHost` writes a terminal marker onto the `TradingSession` row (`EndedAt` or a
   status) in the same breath as the final snapshot/order flush it already does.
2. **Score at the boundary.** Each registered portfolio's final mark-to-market becomes a
   `ChallengeRun` row keyed `(definitionId, baselineDigest, userId)` — the number the
   leaderboard ranks. The snapshot journal + `PlayerOrders` log stay the audit trail.
3. **Ended means ended.** `JoinSession` rejects terminal sessions (spectate/replay of a
   finished run is a later, deliberate feature — not the accidental default). The lobby's
   rejoin path is unaffected: the registry only tracks live runs.
4. **Unbounded free play** never finalizes (no budget → no score) — ending it is closing the
   tab, as today. Only budgeted runs produce rows.
