---
status: REVIEW — codebase audit 2026-07-18
created: 2026-07-18
related: "[[Core Simulation]], [[Session Types & Bot Seeding]], [[Admin Gametype Builder — Tickets]]"
---

# Backend Gameplay Extensibility Review

Audit of **MarketSimApi** gameplay extensibility as of 2026-07-18. Maps what the backend
already supports, where extension seams live, and which gaps block new gameplay without code
changes. Cross-referenced to actionable tickets in
[[Admin Gametype Builder — Tickets]].

> Companion to [[Core Simulation]] (canonical engine description) and
> [[Session Types & Bot Seeding]] (policy-composed game types). Where this review notes
> "designed but not wired," see the ticket breakdown for planned work.

---

## 1. Executive summary

MarketSimApi is architected for **data-driven game modes** (`SessionDefinition` policy rows)
and **code-driven market behaviour** (simulation engine, bot strategies, hardcoded constants).
The strongest extension seams are:

| Seam | Extensibility | Ticket / doc |
|------|---------------|--------------|
| Game-type policies (seed, span, budget, pacing lock) | **High** — DB + admin API | [[Admin Gametype Builder — Tickets#AGB-2]] |
| Universe subset (ordered ticker list) | **Medium** — 2–12 symbols from static grid | [[Admin Gametype Builder — Tickets#AGB-3]] |
| News catalogue + OpenRandom / None | **High** — CRUD + definition fields | [[Admin Gametype Builder — Tickets#AGB-4]] |
| Publish / baseline digest | **High** — preview + pin fingerprints | [[Admin Gametype Builder — Tickets#AGB-5]] |
| Bot strategies (`ITradingStrategy`) | **Medium** — compile-time only | *(later — see §5)* |
| Bot population (`BotMix`) | **Low today** — always `Default` | *(gap — see §5)* |
| Custom tickers / sectors | **None** — static 12-symbol grid | [[Admin Gametype Builder — Tickets#AGB-3b]] |
| Turn-based news waves | **None** — enum reserved | [[Admin Gametype Builder — Tickets#AGB-4]], [[News Delivery Modes]] |
| Leaderboards / scoring | **None** — digest exists, no ranking layer | [[Admin Gametype Builder — Tickets#AGB-12]], [[Scoring Policy & Leaderboards]] |

**Bottom line:** adding a new *challenge mode* with different pacing, horizon, news cadence, and
universe subset is already feasible via the admin builder pipeline. Adding a new *market feel*
(different bots, new instruments, wave-paused news, per-mode bankroll) still requires engine or
hub work.

---

## 2. Architecture layers

```mermaid
flowchart TB
    subgraph API["MarketSimApi (API)"]
        REST["REST Controllers"]
        HUB["SessionHub (SignalR)"]
    end

    subgraph APP["MarketSimApi.Application"]
        FEAT["Features (MediatR)\nAuth · Sessions · News · Portfolios"]
        SIM["Simulation Engine\nSessionMarket · MarketSimulation"]
        STRAT["Strategies (ITradingStrategy)"]
        DET["Determinism\nSeeds · Digests · Fingerprinter"]
    end

    subgraph DOM["MarketSimApi.Domain"]
        SD["SessionDefinition"]
        TS["TradingSession"]
        NE["NewsEvent"]
    end

    subgraph INF["MarketSimApi.Infrastructure"]
        EF["EF Core + Migrations"]
        SEED["SeedData · NewsSeedData"]
    end

    REST --> FEAT
    HUB --> SIM
    FEAT --> DOM
    FEAT --> EF
    SIM --> STRAT
    SIM --> DET
    EF --> SEED
```

**Key paths:**

| Layer | Path |
|-------|------|
| Game-type entity | `backend/MarketSimApi/MarketSimApi.Domain/Entities/SessionDefinition.cs` |
| Policy enums | `.../SessionPolicies.cs` |
| Multi-instrument engine | `.../Application/Simulation/SessionMarket.cs` |
| Single-instrument engine | `.../Application/Simulation/MarketSimulation.cs` |
| Bot architecture | `.../Application/Simulation/BotMix.cs`, `ITradingStrategy.cs` |
| Strategies (11 impls) | `.../Application/Simulation/Strategies/` |
| Session runtime | `.../MarketSimApi/Hubs/SessionHub.cs` |
| Warmup | `.../Application/Simulation/Loading/LoadSessionService.cs` |
| Determinism | `.../Application/Simulation/Determinism/` |
| Golden-master tests | `.../MarketSimApi.Tests/DeterminismTests.cs` |

**DI note:** simulation types are **not** registered in DI — `SessionHub` constructs
`SessionMarket` imperatively. There is no plugin host for strategies or shock algorithms.

---

## 3. End-to-end gameplay flow

```mermaid
flowchart TB
    subgraph Author["Admin authoring"]
        A1["SessionDefinition CRUD\n[[Admin Gametype Builder — Tickets#AGB-2]]"]
        A2["NewsEvent CRUD"]
        A3["Preview fingerprint\n[[Admin Gametype Builder — Tickets#AGB-5]]"]
        A4["Publish → CatalogueHash + BaselineDigest"]
        A1 --> A3 --> A4
        A2 --> A3
    end

    subgraph Play["Live session"]
        P1["POST /api/sessions"]
        P2["TradingSession snapshot"]
        P3["SignalR JoinSession"]
        P4["Build SessionMarket"]
        P5["Warmup: 500 ticks\nLoadSessionService"]
        P6["Sim loop: Step() / TickRateMs"]
        P7["Broadcast SessionTick"]
        P1 --> P2 --> P3 --> P4 --> P5 --> P6 --> P7
    end

    A4 -.-> P1
    P5 --> CLIENT["Client"]
    P7 --> CLIENT
```

### SignalR surface (`/hubs/session`)

| Client → Server | Purpose |
|-----------------|---------|
| `JoinSession` | Warmup + join group |
| `PlaceOrder` / `CancelOrder` | Authenticated trading |
| `SetTickRate` | Pacing (if not locked) |

| Server → Client | Purpose |
|-----------------|---------|
| `SessionLoadProgress` | Warmup stages |
| `SessionWarmup` | Pre-game OHLCV |
| `SessionTick` | Live market frame |
| `PortfolioUpdate` / `OrderUpdate` | Owner events |
| `SessionEnded` | Tick budget exhausted |

Spectating requires no JWT; trading and portfolios require identity.

---

## 4. Single-tick engine

```mermaid
flowchart LR
    STEP["SessionMarket.Step()"]

    subgraph Session["Session-level"]
        E1["Expire shocks"]
        E2["SpawnDueShocks\nOpenRandom / None"]
        E3["Sector baseline pressure"]
        E4["Per-instrument pressure"]
    end

    subgraph Inst["MarketSimulation.Step() per symbol"]
        I1["Drift anchor"]
        I2["Player orders"]
        I3["Sample bots from BotMix"]
        I4["ITradingStrategy.Decide"]
        I5["OrderBook match"]
        I6["MarketTick"]
    end

    STEP --> E1 --> E2 --> E3 --> E4
    E4 --> I1 --> I2 --> I3 --> I4 --> I5 --> I6
```

Determinism: market path = `f(seed, catalogueHash, simSpan, tickIndex, universe, newsPolicy, botMix)`
**until a player trades** — then shared books legitimately diverge ([[Core Simulation]] §6).

---

## 5. Extension seams — what works today

### 5.1 Policy-composed game types (high extensibility)

`SessionDefinition` bundles small policies — no subclass hierarchy
([[Session Types & Bot Seeding]] §2). Implemented fields:

| Policy | Options | Fingerprinted? |
|--------|---------|----------------|
| `SeedPolicy` | RandomPerRun, Fixed | Fixed seed yes |
| `SimSpanPerTickSeconds` | e.g. 1s, 60s, 23400s | Yes |
| `TickRatePolicy` | UserControlled, Locked | No (hub pacing) |
| `DurationPolicy` | Unbounded, TickBudget | Budget yes |
| `NewsMode` | OpenRandom, None *(TurnBased = 2, unbuilt)* | Yes |
| `NewsSpawnIntervalTicks` | OpenRandom cadence | Yes |
| `UniverseSymbolsJson` | Ordered subset of 12 tickers | Yes |

Built-in seeded rows live in `SeedData.cs` (Free Play + 3 challenges). Admin-authored rows
follow the same shape via [[Admin Gametype Builder — Tickets#AGB-2]].

### 5.2 News / shocks (high extensibility)

- **Authoring:** `NewsEvent` entity + admin CRUD (`NewsController`)
- **Seed catalogue:** `NewsSeedData.cs` — 100 deterministic templates
- **Runtime:** sector-grouped spawn, `{ticker}` / `{sector}` prose substitution
- **Modes live:** `OpenRandom`, `None`
- **Mode missing:** `TurnBased` — [[Admin Gametype Builder — Tickets#AGB-4]], [[News Delivery Modes]]

### 5.3 Trading strategies (medium — code only)

```csharp
public interface ITradingStrategy {
    OrderIntent? Decide(MarketView marketView, TickContext tickContext);
}
```

Eleven implementations under `Application/Simulation/Strategies/` (momentum, mean reversion,
market maker, whale, news overreactor, etc.). All randomness via injected `IRandomSource`.

**Adding a strategy:** implement interface → register in `BotMix` → add determinism test if
mix affects pinned scenarios. No runtime registration, no JSON-defined bots.

### 5.4 Publish / verify pipeline (high extensibility)

[[Admin Gametype Builder — Tickets#AGB-5]] — `ScenarioFingerprinter` runs headless warmup,
stores `CatalogueHash` + `BaselineDigest` on fixed-seed definitions. Golden-master tests in
`DeterminismTests.cs` pin all seeded challenge digests.

---

## 6. Hardcoded blockers

```mermaid
flowchart LR
    subgraph Easy["Data-driven ✅"]
        SD["SessionDefinition"]
        NEWS["NewsEvent catalogue"]
        UNI["UniverseSymbolsJson"]
    end

    subgraph Hard["Code-bound ❌"]
        BM["BotMix.Default\n(hub: BotMix null)"]
        TICK["TradingSymbol\n12 fixed tickers"]
        WU["Warmup = 500 ticks"]
        RULES["Circuit breaker, anchor,\nstarting cash, book depth"]
        TB["TurnBased news"]
        HOST["SessionHub in-process"]
    end

    SD --> HUB["SessionHub"]
    HUB --> BM
    HUB --> WU
    BM --> SIM["MarketSimulation"]
```

| Constant / gap | Location | Ticket / follow-up |
|----------------|----------|-------------------|
| **Bot mix not per definition** | `SessionHub.BuildSessionAsync` passes `BotMix: null` → `Default` | Not ticketed — extend [[Session Types & Bot Seeding]] §3 *(later BotMix)* |
| **Static 4×3 instrument grid** | `TradingSymbol.All` | [[Admin Gametype Builder — Tickets#AGB-3b]] |
| **Warmup length 500** | `LoadSessionService.WarmupTickCount` | — *(not yet ticketed)* |
| **Starting cash $100k** | `PortfolioDefaults` | [[Admin Gametype Builder — Tickets#AGB-15]] |
| **Circuit breaker 10%/tick** | `MarketSimulation` | — |
| **TurnBased news** | `NewsMode` enum slot 2 | [[Admin Gametype Builder — Tickets#AGB-4]] |
| **In-process sessions** | `SessionHub` static dictionary | Horizontal scale — design TBD |
| **Leaderboards** | No `ChallengeRun` layer | [[Admin Gametype Builder — Tickets#AGB-12]] |
| **Global macro waves** | No backend notion | [[Admin Gametype Builder — Tickets#AGB-13]] |

---

## 7. Ticket cross-reference matrix

How this audit maps onto [[Admin Gametype Builder — Tickets]]:

| Ticket | Title | Audit finding |
|--------|-------|---------------|
| [[Admin Gametype Builder — Tickets#AGB-1]] | Admin role + auth gate | Implemented — builder/news writes gated |
| [[Admin Gametype Builder — Tickets#AGB-2]] | Definition CRUD | **Shipped** — core write surface exists |
| [[Admin Gametype Builder — Tickets#AGB-3]] | Per-definition universe | **Partial** — `UniverseSymbolsJson` live; v1 = subset of 12 only |
| [[Admin Gametype Builder — Tickets#AGB-3b]] | Custom symbols/sectors | **Gap** — still requires compile-time grid |
| [[Admin Gametype Builder — Tickets#AGB-4]] | NewsPolicy + catalogue selection | **Partial** — `NewsMode` + spawn interval live; TurnBased + subset TBD |
| [[Admin Gametype Builder — Tickets#AGB-5]] | Publish pipeline | **Shipped** — preview + digest pin |
| [[Admin Gametype Builder — Tickets#AGB-6]] – [[Admin Gametype Builder — Tickets#AGB-10]] | Frontend builder | Frontend concern — see [[Admin Gametype Builder]] |
| [[Admin Gametype Builder — Tickets#AGB-11]] | Backplate image | **Shipped** — presentation-only, non-fingerprinted |
| [[Admin Gametype Builder — Tickets#AGB-12]] | Leaderboard on publish | **Gap** — scoring layer unbuilt |
| [[Admin Gametype Builder — Tickets#AGB-13]] | Global news waves | **Gap** — no backend notion |
| [[Admin Gametype Builder — Tickets#AGB-14]] | Power-user publish tier | **Shelved** |

### Gaps **not yet ticketed** (candidates for new tickets)

1. **Per-definition `BotMix`** — wire mix table to `SessionDefinition`; hub resolves instead of `null`
2. **Configurable warmup tick count** — currently hardcoded 500 ([[Trading Chart & Price History]] §5)
3. **Per-definition starting cash / circuit-breaker** — [[Admin Gametype Builder — Portfolio Policy Extensions]] · [[Admin Gametype Builder — Tickets#AGB-15]]
4. **Max trades cap** — [[Admin Gametype Builder — Portfolio Policy Extensions]] · [[Admin Gametype Builder — Tickets#AGB-16]]
5. **Runtime strategy registration** — only if [[Player Bot Builder]] needs plug-in bots

---

## 8. Recommended extension workflows

```mermaid
flowchart TD
    Q{"What are you extending?"}

    Q -->|"New challenge / pacing"| W1["SessionDefinition row\nPreview → Publish\n[[Admin Gametype Builder — Tickets#AGB-5]]"]
    Q -->|"New shock story"| W2["NewsEvent CRUD\nRe-publish fixed definitions"]
    Q -->|"Smaller instrument set"| W3["UniverseSymbolsJson\n[[Admin Gametype Builder — Tickets#AGB-3]]"]
    Q -->|"New bot personality"| W4["ITradingStrategy + BotMix\nDeterminism test"]
    Q -->|"New ticker / sector"| W5["TradingSymbol + re-fingerprint ALL\n[[Admin Gametype Builder — Tickets#AGB-3b]]"]
    Q -->|"Wave-paused news"| W6["TurnBased mode\n[[News Delivery Modes]] · [[Admin Gametype Builder — Tickets#AGB-4]]"]

    W1 --> TEST["DeterminismTests golden master"]
    W2 --> TEST
    W3 --> TEST
    W4 --> TEST
    W5 --> TEST
    W6 --> TEST
```

### A. New game mode (policy-only — lowest friction)

1. Admin: create definition ([[Admin Gametype Builder — Tickets#AGB-2]])
2. Set seed, span, tick rate lock, budget, universe, news mode
3. Preview → verify opening tape ([[Admin Gametype Builder — Tickets#AGB-5]])
4. Publish fixed-seed definitions to pin digest
5. Frontend starts session with `definitionID`, clients join hub

### B. New shock content

1. Admin CRUD via `api/news`
2. Re-publish affected fixed-seed definitions (catalogue hash drift)
3. Update golden-master expectations if seed catalogue changes

### C. New bot behaviour

1. Implement `ITradingStrategy` in `Strategies/`
2. Add archetype to a `BotMix` preset
3. Wire mix into `SessionMarketConfig` *(today: change `SessionHub` — future: definition field)*
4. Re-publish pinned scenarios if mix is a determinism input

---

## 9. Auth vs gameplay

| Action | Auth | Role |
|--------|------|------|
| Start / join session (spectate) | Open | — |
| List definitions | Open | — |
| Trade / portfolio SignalR | JWT required | User |
| Definition / news writes | JWT required | Admin |
| Portfolio history REST | JWT required | Self |

Gameplay is intentionally **spectator-friendly**. Competitive fairness relies on fixed-seed
baselines + digest verification, not on hiding the tape.

---

## 10. Suggested priority (engineering)

Aligned with [[Admin Gametype Builder — Tickets#Suggested delivery order]] plus audit gaps:

1. **Complete v1 builder path** — [[Admin Gametype Builder — Tickets#AGB-6]] through [[Admin Gametype Builder — Tickets#AGB-10]] if any frontend gaps remain
2. **TurnBased news** — [[News Delivery Modes]] engine + [[Admin Gametype Builder — Tickets#AGB-4]] / [[Admin Gametype Builder — Tickets#AGB-9]]
3. **Per-definition BotMix** — unlock different market *feel* without new strategies
4. **Scoring / leaderboard** — [[Admin Gametype Builder — Tickets#AGB-12]] + [[Scoring Policy & Leaderboards]]
5. **Custom instruments** — [[Admin Gametype Builder — Tickets#AGB-3b]] only when content needs new tickers

---

## See also

- [[Core Simulation]] — canonical engine description
- [[Session Types & Bot Seeding]] — policy model + bot seeding design
- [[Admin Gametype Builder]] — portal design
- [[Admin Gametype Builder — Tickets]] — actionable ticket breakdown
- [[News Delivery Modes]] — TurnBased / OpenRandom / None design
- [[Trading Chart & Price History]] — client-side history + warmup contract
- [[Scoring Policy & Leaderboards]] — unbuilt scoring layer
