---
status: REQUIREMENTS — extension spec for admin builder
created: 2026-07-18
related: "[[Admin Gametype Builder]], [[Admin Gametype Builder — Tickets]], [[Portfolios & Snapshots]], [[Backend Gameplay Extensibility Review]]"
---

# Admin Gametype Builder — Portfolio Policy Extensions

Extension requirements for two new **player-layer policies** on `SessionDefinition`:

1. **Starting cash** — bankroll each competitor opens with
2. **Max allowable trades** — cap on how many trades a player may complete in a run

These are **game-mode knobs for the admin builder**, not market-engine inputs. They do not
change the seeded baseline market path ([[Core Simulation]] §6) and therefore **must not** fold
into `BaselineDigest` / `CatalogueHash`.

> Tracks [[Portfolios & Snapshots]] §9 (starting cash called out as open) and
> [[Scoring Policy & Leaderboards]] §1 (starting cash on the mock `SessionDefinition`).
> Actionable tickets: [[Admin Gametype Builder — Tickets#AGB-15]],
> [[Admin Gametype Builder — Tickets#AGB-16]].

---

## 1. Why these belong on the definition

| Knob | Game-design intent | Example |
|------|-------------------|---------|
| **Starting cash** | Same baseline tape, different capital constraints | $10k day-trader sprint vs $500k portfolio challenge |
| **Max trades** | Force selectivity / discourage churn | "10 trades max" ironman mode |

Both are already anticipated in design notes but **not implemented**:

- `PortfolioDefaults.StartingCash = 100_000m` is hardcoded in `SessionHub.RegisterPortfolioAsync`
- No trade-count cap exists anywhere in the order pipeline

---

## 2. Design principles

1. **Policy on `SessionDefinition`, snapshot on `TradingSession`** — same pattern as tick
   budget, universe, and news mode. A run is self-describing even if the definition is edited
   later ([[Session Types & Bot Seeding]] §3).
2. **Player-layer only** — affects portfolios and order acceptance, not `SessionMarket.Step()`.
   Baseline determinism (no-player golden master) stays unchanged.
3. **Presentation + enforcement, not security** — server enforces on `PlaceOrder`; UI shows
   limits in the trade ticket. Same trust model as tick-rate lock.
4. **Same value for every competitor** — one bankroll and one trade cap per run; no per-user
   overrides in v1.

---

## 3. Starting cash

### 3.1 Domain shape

```csharp
// SessionDefinition (add)
public decimal StartingCash { get; set; }   // default 100_000

// TradingSession (snapshot at start)
public decimal StartingCash { get; set; }
```

| Field | Type | Default | Notes |
|-------|------|---------|-------|
| `StartingCash` | `decimal(18,2)` | `100_000` | Same for every joiner in the run |

**Semantics**

- Applied when `SessionPortfolio` row is **first created** for `(sessionId, userId)`.
- Rejoin reads existing row — bankroll does not reset on reconnect.
- **Free play** (no definition): continue using `PortfolioDefaults.StartingCash` unless/until
  ad-hoc free play gets its own defaults row.

**Validation (create/update definition)**

| Rule | Value |
|------|-------|
| Minimum | `1_000` (prevent toy accounts that break ticket UX) |
| Maximum | `10_000_000` (generous ceiling; blocks typo-scale values) |
| Precision | 2 decimal places |

**Fingerprinting:** **No** — does not affect baseline market digest. Safe to change on a
published definition without invalidating `BaselineDigest` (but see immutability policy in
[[Admin Gametype Builder — Tickets#AGB-5]] — cosmetic/player knobs may still be editable if
product wants post-publish bankroll tweaks).

### 3.2 Backend touchpoints

| Layer | Change |
|-------|--------|
| `SessionDefinition` + `TradingSession` | New column + EF migration |
| `StartSessionInteractor` | Copy `StartingCash` from definition → session snapshot |
| `JoinSessionResponse` / hub run config | Expose resolved `StartingCash` to `SessionHub` |
| `SessionHub.RegisterPortfolioAsync` | Pass snapshot value to `GetOrCreateAsync`, not `PortfolioDefaults` |
| `CreateSessionDefinition` / `Update` | InputPort + Validator + controller DTO |
| `SeedData` | Optionally differentiate challenges (e.g. Day Trader = 50_000) |

**Files (expected):**

- `MarketSimApi.Domain/Entities/SessionDefinition.cs`
- `MarketSimApi.Domain/Entities/TradingSession.cs`
- `MarketSimApi.Application/Features/Sessions/Start/StartSessionInteractor.cs`
- `MarketSimApi.Application/Features/Sessions/Join/JoinSessionResponse.cs`
- `MarketSimApi/Hubs/SessionHub.cs` (`RegisterPortfolioAsync`)
- `MarketSimApi.Application/Features/Sessions/Definitions/Create|Update/*`
- `MarketSimApi.Infrastructure/Persistence/MarketSimDbContext.cs` + migration

### 3.3 Frontend (builder + play)

| Surface | Behaviour |
|---------|-----------|
| **Builder policy panel** ([[Admin Gametype Builder — Tickets#AGB-7]]) | Currency input, formatted with thousands separators; show default hint "$100,000" |
| **Trade ticket / portfolio sidebar** | Display starting cash + current cash (already partially there) |
| **Session start response** | Optional: expose `startingCash` so UI can label the run before first `PortfolioUpdate` |

### 3.4 Acceptance criteria (AGB-15)

- [ ] Admin can set starting cash on create/update definition
- [ ] Starting a session snapshots the value on `TradingSession`
- [ ] First authenticated join creates portfolio with that cash (DB + live state)
- [ ] Rejoin preserves existing portfolio (no double bankroll)
- [ ] Golden-master determinism tests unchanged (no-player baseline)
- [ ] Existing seeded definitions migrate with `100_000` default

---

## 4. Max allowable trades

### 4.1 Semantics (decision)

**Recommended v1 definition:** count **completed executions**, not button clicks.

| Event | Counts toward cap? |
|-------|-------------------|
| Order reaches `Filled` | **Yes** — 1 trade |
| Order reaches `PartiallyFilled` (terminal) | **Yes** — 1 trade (partial still consumed a trade slot) |
| `Working` / armed stop not yet fired | **No** |
| `Cancelled` before any fill | **No** |
| `Rejected` at placement | **No** |

**Rationale:** matches player intent ("how many times did I trade?"), aligns with
[[Order Placement & Trading]] ActionLog rows that represent real market participation, and
avoids punishing exploratory limit orders that never fill.

**Alternative (document but defer):** cap **order placements** (every accepted `PlaceOrder`).
Stricter, easier to enforce at hub entry, but feels punitive for cancelled limits. Flag as
v2 `TradeLimitMode` if needed.

### 4.2 Domain shape

```csharp
// SessionDefinition (add)
public int? MaxTrades { get; set; }   // null = unlimited

// TradingSession (snapshot)
public int? MaxTrades { get; set; }
```

| Field | Type | Default | Notes |
|-------|------|---------|-------|
| `MaxTrades` | `int?` | `null` | `null` = no cap (free play, most challenges) |

**Validation**

| Rule | Value |
|------|-------|
| When set | `>= 1` |
| Maximum | `10_000` (sanity; real game-design values likely 1–500) |
| Null | Unlimited |

**Fingerprinting:** **No** — player-layer only.

### 4.3 Enforcement point

Enforce in **`SessionHub.PlaceOrder`** *before* queueing to the sim thread, and re-check on
the sim thread when a trigger fires (stop/take-profit auto-sells count as trades when they
fill).

```mermaid
flowchart TD
    PO["PlaceOrder / trigger fires"]
    AUTH["Authenticated + portfolio registered"]
    CAP{"CompletedTrades >= MaxTrades?"}
    REJ["Reject: HubException\n'Trade limit reached'"]
    Q["Queue order to sim thread"]

    PO --> AUTH --> CAP
    CAP -->|yes| REJ
    CAP -->|no or unlimited| Q
```

**Count source (recommended):** query `PlayerOrders` for `(SessionID, UserID)` where
`Status IN (Filled, PartiallyFilled)`. Cache a running counter on `SessionPortfolioState`
(increment on terminal fill) to avoid per-order DB round-trips — flush stays consistent with
`IPlayerOrderWriter` batch.

**Edge cases**

| Case | Behaviour |
|------|------------|
| Partial fill uses last slot | Allowed — terminal `PartiallyFilled` consumes 1 trade |
| Stop-loss fires after manual sells exhausted cap | Reject at fire time if cap already reached |
| Session end | Cancel working orders (existing behaviour); no refund of trade slots |
| Spectator | N/A — cannot place orders |

### 4.4 Backend touchpoints

| Layer | Change |
|-------|--------|
| `SessionDefinition` + `TradingSession` | New nullable column + migration |
| `StartSessionInteractor` | Snapshot `MaxTrades` |
| `JoinSessionResponse` / hub config | Expose to `RunningSession` |
| `SessionHub.PlaceOrder` | Pre-check trade count |
| `RunningSession` / `SessionPortfolioState` | Optional in-memory `CompletedTradeCount` |
| `MarketSimulation` player flow | Pre-check when arming/firing triggers (or hub-level only if triggers always originate from prior placement) |
| Create/Update definition features | InputPort + Validator + DTO |
| `PlayerOrderFlowTests` | New cases: cap reached → reject; under cap → allow |

**Files (expected):** same pattern as §3.2 plus order pipeline under
`Application/Simulation/Trading/` and `SessionHub.cs`.

### 4.5 Frontend

| Surface | Behaviour |
|---------|-----------|
| **Builder** ([[Admin Gametype Builder — Tickets#AGB-7]]) | Optional numeric field; empty = unlimited; helper text explaining what counts |
| **Trade ticket** | Show `Trades: 7 / 10` (or `7 / ∞`); disable buy/sell when at cap |
| **Order rejection** | Surface hub message on ticket (existing error path) |

### 4.6 Acceptance criteria (AGB-16)

- [ ] Admin can set max trades (or leave unlimited) on definition
- [ ] Value snapshotted on `TradingSession` at start
- [ ] `PlaceOrder` rejected with clear message when cap reached
- [ ] Filled and terminal partial fills increment count; cancelled/rejected/working do not
- [ ] Stop/take-profit fills respect cap
- [ ] Frontend shows remaining trades when cap is set
- [ ] Determinism tests unchanged

---

## 5. Builder UI placement

Add a **Portfolio** section to the builder policy panel (after duration/seed, before publish):

```
┌─ Portfolio ─────────────────────────────────────┐
│ Starting cash    [ $ 100,000        ]           │
│ Max trades       [ 10    ]  (blank = unlimited)│
│                  Completed fills count toward  │
│                  the cap.                        │
└─────────────────────────────────────────────────┘
```

Styled per [[Style Guide]] — dashed inputs for numeric policy fields, `ml-hint` for the
trade-count explainer.

---

## 6. Relationship to scoring

[[Scoring Policy & Leaderboards]] already assumes `StartingCash` on the definition for
`ReturnPercent` and leaderboard rows. Shipping AGB-15 **unblocks** scoring implementation
(AGB-12): `ChallengeRun.StartingCash` can copy the session snapshot.

`MaxTrades` is independent of score calculation but may appear on leaderboard metadata
("completed in 8/10 trades") as a display-only field later.

---

## 7. Ticket mapping

| Ticket | Scope |
|--------|-------|
| [[Admin Gametype Builder — Tickets#AGB-15]] | Starting cash — domain → start snapshot → portfolio open → builder field |
| [[Admin Gametype Builder — Tickets#AGB-16]] | Max trades — domain → enforcement → builder field → trade ticket UX |
| [[Admin Gametype Builder — Tickets#AGB-7]] | Builder policy panel hosts both controls |
| [[Admin Gametype Builder — Tickets#AGB-12]] | Leaderboard (downstream; needs starting cash) |

**Suggested order:** AGB-15 → AGB-16 → fold both into AGB-7 UI → AGB-12 when scoring lands.

---

## 8. Out of scope (v1)

- Per-user bankroll overrides
- Trade cap by **order type** (e.g. limits don't count)
- Trade cap by **symbol**
- Shorting / margin (long-only remains — [[Order Placement & Trading]])
- Refunding trade slots on cancel
- Including max trades in baseline digest

---

## See also

- [[Admin Gametype Builder]] — builder design
- [[Admin Gametype Builder — Tickets]] — full ticket breakdown
- [[Backend Gameplay Extensibility Review]] — audit noting these gaps
- [[Portfolios & Snapshots]] — portfolio spine
- [[Order Placement & Trading]] — order lifecycle / ActionLog
- [[Scoring Policy & Leaderboards]] — downstream scoring
