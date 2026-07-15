# MarketLab Manifesto

> *"Learn investing by making decisions, not reading charts."*

> [!note] Founding-vision document — read with the current spec in mind. Two of its ideas
> have since been formally dropped or deferred indefinitely: the **historical replay engine**
> (replays are out of the spec, 2026-07-15; the shipped market is fully procedural) and
> replay-screen UI framing. The built engine's canonical description is [[Core Simulation]].

---

## Vision

### The Problem with Existing Paper Trading Platforms

Most paper trading platforms reproduce the interface of real brokerages — live tickers, order books, watchlists — but strip out the stakes. Without consequence, players develop none of the psychological habits that matter in real investing. They also overwhelm beginners with data and jargon before they have any framework for interpreting it.

The deeper failure: paper trading is passive. You watch. You tinker. You don't *decide under uncertainty*.

### Why Learning Through Simulation is More Engaging

Simulation with structured scenarios changes the equation:

- **Bounded decisions** — a player constructs a portfolio from a defined set of assets, not an infinite market
- **Compressed time** — a decade of market history replays in 10–20 minutes; cause and effect are legible
- **Scored outcomes** — behaviour is measured and reflected back, reinforcing good habits
- **Narrative context** — news events give meaning to price movements; the market tells a story
- **Replayability** — every run is different; players are motivated to experiment

The result is something closer to a game than a tool — and that's the point.

---

## The MarketLab Philosophy

> **"Learn investing by making decisions, not reading charts."**

MarketLab is not a trading platform. It is a **financial decision-making game** that teaches portfolio construction, risk management, and market psychology through replayable scenarios.

Think of it as a blend of:

- A **roguelike game** — random scenarios, permadeath consequences, fresh starts
- A **portfolio simulator** — real financial mechanics, real asset classes
- A **historical replay engine** — authentic events, authentic prices
- An **educational tool** — coaching, scoring, and reflection baked in

The goal isn't to beat the market. **The goal is to make better decisions.**

---

## Core Gameplay Loop

Every game lasts roughly **5–10 minutes**. That matters — it makes the game completable in a sitting and encourages repeat play.

```
Random Scenario
      ↓
Read Market Context
      ↓
Build Portfolio
      ↓
Choose Strategy
      ↓
Replay Begins
      ↓
Market Evolves
      ↓
News Arrives
      ↓
React (or don't)
      ↓
End of Scenario
      ↓
Score + Review
      ↓
Learn
      ↓
Play Again
```

The **Decision → Consequence → Reflection** loop is the core learning mechanism. Every phase is designed to surface a lesson.

---

## Game Modes

### Mode 1 — Historical Challenge

The engine randomly selects:

| Parameter | Examples |
|-----------|---------|
| **Year** | 1999, 2008, 2020, 2022 |
| **Scenario** | Dot-com bubble, Financial Crisis, COVID crash, AI boom, Crypto winter, Oil crash, Vaccine rally |
| **Available Assets** | AAPL, MSFT, JNJ, XOM, Gold ETF, Treasuries, Cash |

The player begins with **$100,000** and only information that was knowable at the starting date — no future knowledge.

**Optional strategies the player can assign:**

| Strategy | Behaviour |
|----------|-----------|
| Hold | Never sell |
| Trailing Stop | Sell if price falls 10% |
| Take Profit | Sell after +20% gain |
| Dollar Cost Average | Buy every X replay cycles |
| Rebalance Monthly | Auto-rebalance to target weights |
| Panic Sell | Sell on negative news events |

During replay, **market events appear naturally**:

> *Federal Reserve raises rates. Apple announces iPhone. Oil pipeline attacked. Bank collapses. COVID discovered.*

The player chooses whether to react. The end screen surfaces metrics beyond simple profit.

---

### Mode 2 — AI Market

Instead of replaying history, the AI becomes the **market narrator**. Every company has procedurally generated attributes:

```
Sector · Revenue · Debt · Sentiment · Momentum · Growth · Risk
```

The AI invents believable, contextually plausible news:

- *"Solar startup wins government contract."* → +12% expected impact
- *"CEO resigns unexpectedly."* → −8% expected impact

News **influences** price — it does not determine it. The market remains stochastic. This means every run is unique and no two players experience the same scenario.

**Bonus mechanic:** the AI occasionally generates *misleading* news — exactly as real markets do. Players must decide what to trust.

---

### Mode 3 — Fund Manager Career

The player progresses through seasons rather than single games:

```
Quarter 1 → Quarter 2 → Quarter 3 → Year End
```

Each season has **client-defined objectives**, for example:

- *Maximum 10% drawdown*
- *Beat the S&P by 5%*
- *Generate income*
- *Avoid technology stocks*

Different clients have different constraints — just like real fund management. Success earns:

```
Reputation · AUM · Unlocks · Difficulty progression
```

Rather than just money, players accumulate a career history.

---

### Future Expansion — Black Swan Mode

Every replay carries a probability of an unexpected macro event:

> Pandemic · War · Fraud · Interest rate shock · Flash crash · Cyber attack

Players cannot predict them. Exactly like investing.

### Future Expansion — Beat the Hedge Fund

Compete simultaneously against AI managers with distinct personalities:

| AI Manager | Style |
|------------|-------|
| Value Investor | Buys undervalued, holds long |
| Momentum Trader | Chases trends |
| Day Trader | High frequency reactions |
| Risk Manager | Minimises drawdown above all |
| Dividend Investor | Prioritises yield |

All portfolios visible simultaneously. Highly replayable.

---

## Learning Objectives

Players internalise these concepts **without reading a textbook**:

- **Diversification** — why concentration amplifies risk
- **Correlation** — assets that move together provide no protection
- **Position sizing** — being right isn't enough if the bet is too small or too large
- **Hedging** — using gold, bonds, or cash as shock absorbers
- **Risk management** — drawdown limits, stop losses, rebalancing
- **Emotional discipline** — panic selling vs. holding conviction
- **Market psychology** — sentiment, news overreaction, FOMO
- **News interpretation** — signal vs. noise
- **Opportunity cost** — the cost of holding cash
- **Market cycles** — sector rotation, macro phases
- **Why "being right" isn't enough** — if your position sizing is wrong

---

## Scoring System

### The Problem with Raw Profit

Profit alone encourages reckless behaviour. A player who goes all-in on one stock occasionally wins by luck, despite making poor decisions. MarketLab should reward *process*, not *outcome*.

### Composite Scoring Formula

```
Final Score
  = Return
  + Risk Management
  + Diversification
  + Capital Efficiency
  + News Interpretation
  + Strategy Consistency
  − Excessive Drawdown
  − Panic Trading
```

A player with a solid return and a well-balanced portfolio **outscore** someone who got lucky on a single speculative bet.

### Performance Tiers

| Tier | Criteria |
|------|----------|
| **Bronze** | Positive return; poor risk management |
| **Silver** | Good return; reasonable diversification; limited panic |
| **Gold** | Strong composite score across all dimensions |

### XP and Achievements

- XP earned per completed scenario
- Achievements unlock for specific behaviours: *first gold rating, held through a crash, perfectly diversified portfolio, ignored all misleading news*
- Achievements drive replayability and signal mastery

---

## UI Mockups

### Dashboard
The home screen. Shows active game mode, recent run history, XP progress, achievement unlocks, and quick-start options.

### Portfolio Builder
Drag-and-drop or slider-based allocation across available assets. Real-time diversification score and risk indicator update as the portfolio is constructed. Strategy selector per asset class.

### Replay Screen
Animated candlestick or line charts per asset. Portfolio value curve. Event markers on the timeline. Speed controls (pause / 1× / 5× / max). Live news feed panel.

### News Timeline
Chronological feed of market events. Each event is colour-coded by type (macro, company, geopolitical). Players can click an event to see what impact it had in hindsight.

### AI Coach Panel
Post-game coaching overlay. The AI coach surfaces 3–5 specific observations:

> *"You concentrated 80% in technology just before the dot-com collapse."*
> *"Holding 20% gold reduced your maximum drawdown by 35%."*
> *"Your panic sale on day 14 cost you 8% of final return."*

### End-of-Game Analysis
Full scorecard. Return, volatility, worst drawdown, Sharpe ratio, diversification score, cash usage, reaction timing, events ignored, events overreacted to. Breakdown of composite score. Replay button.

---

## Technical Architecture

### C# Simulation Engine
- Core domain logic in a clean architecture backend (.NET 8)
- MediatR for command/query separation
- Portfolio engine: tracks positions, calculates P&L, enforces strategies
- Event engine: schedules and applies market events to prices
- News engine: selects or generates contextually appropriate events
- Price engine: stochastic price evolution influenced by events and sector trends

### React Frontend
- Vite + TypeScript
- Tailwind CSS + shadcn/ui components
- Real-time chart rendering (Recharts or lightweight-charts)
- Smooth replay animation driven by SignalR events

### SignalR
- Real-time push from simulation engine to frontend
- Price tick stream, event stream, portfolio update stream
- Enables live replay feel without polling

### SQL (SQL Server / PostgreSQL)
- Historical price data
- Scenario definitions
- Player run history and scores
- Career mode progression

### Background Services
- .NET hosted services running simulation cycles
- Tick scheduler advances market state at configured replay speed
- Event scheduler fires news events at historically accurate or AI-generated timings

### AI Services
- Mode 2: AI market narrator generating synthetic companies and news
- AI coach: post-game analysis generating personalised feedback
- Claude API (Anthropic) — generation tasks scoped to structured prompts with financial context

---

## System Diagrams

### Component Architecture

```
[ React Frontend ]
        ↕ SignalR / HTTP
[ ASP.NET Core API ]
        ↕
[ Application Layer (MediatR) ]
        ↕
[ Domain Layer ]
   ├── Portfolio Engine
   ├── Event Engine
   ├── News Engine
   └── Price Engine
        ↕
[ Infrastructure ]
   ├── SQL Database
   ├── Background Services
   └── AI Services (Anthropic)
```

### Data Flow

```
Scenario Seed
    → Price History Loaded
    → Event Schedule Built
    → Portfolio Constructed
    → Simulation Loop Starts
        → Tick Advances
        → Prices Updated
        → Events Fired
        → SignalR Pushes to Frontend
        → Player Reacts (optional)
    → End Condition Met
    → Score Calculated
    → Coach Analysis Generated
    → Results Persisted
```

### Simulation Loop

```
Tick Timer Fires
    → Apply strategy behaviours (trailing stops, rebalancing, DCA)
    → Check scheduled events for this tick
    → Apply event price impact
    → Add stochastic noise to all prices
    → Recalculate portfolio value
    → Emit tick to SignalR hub
    → Advance tick counter
```

### Event Engine

Each event has:

```
Trigger (date or probability)
Target (company, sector, or macro)
Impact (percentage change influence, not deterministic)
Sentiment (positive / negative / ambiguous)
Headline text
Coach annotation
```

### Portfolio Engine

Tracks per position:

```
Asset · Quantity · Average Cost · Current Price · Unrealised P&L
```

Aggregates:

```
Total Value · Cash · Invested % · Sector Weights · Drawdown · Sharpe
```

Enforces strategies each tick before market prices are applied.

### News Engine

**Historical mode:** selects real events from the database matching the scenario's date range and sector.

**AI mode:** prompts the AI with company attributes and a market state snapshot; AI returns a headline, sentiment, and impact estimate; engine applies noise around the estimate.

---

## Development Roadmap

### Phase 1 — MVP (Historical Challenge)

- [ ] Backend simulation engine: portfolio, price, event, news engines
- [ ] 3–5 hardcoded historical scenarios (2008, Dot-com, COVID)
- [ ] Basic portfolio builder UI
- [ ] Replay screen with animated charts and news feed
- [ ] Composite score calculation
- [ ] End-of-game summary screen
- [ ] SignalR real-time tick delivery

### Phase 2 — Historical Replay Expansion

- [ ] Scenario randomiser with broader date range
- [ ] Expanded asset universe (sectors, ETFs, bonds, commodities)
- [ ] Full news timeline with hindsight annotations
- [ ] Optional strategy selection per asset
- [ ] Bronze / Silver / Gold tier awards
- [ ] XP system and basic achievements

### Phase 3 — AI Coach

- [ ] Post-game coach analysis via Claude API
- [ ] Structured coaching prompts covering diversification, drawdown, news reaction
- [ ] Coach panel in UI with expandable insight cards
- [ ] Personalised feedback based on player's specific decisions

### Phase 4 — Synthetic Markets (AI Market Mode)

- [ ] Procedurally generated company universe
- [ ] AI news generation pipeline
- [ ] Misleading news mechanic
- [ ] Fully unique runs — no two games identical

### Phase 5 — Career Mode

- [ ] Season structure (quarterly objectives)
- [ ] Client profiles with constraints
- [ ] Reputation and AUM progression system
- [ ] Multi-season career history and statistics

---

## Stretch Goals

| Goal | Description |
|------|-------------|
| **Historical News Integration** | Ingest real headlines from an archive API; surface them at the correct date in replay |
| **Scenario Editor** | Let players define custom scenarios: choose year, assets, events, objectives |
| **Multiplayer Portfolio Competitions** | Asynchronous or live head-to-head on the same scenario |
| **AI-Generated Companies** | Full synthetic market with AI-named companies, logos, and backstories |
| **Community Scenarios** | Players publish and rate scenarios; leaderboards per scenario |
| **Steam Achievements** | Full achievement system if packaged as a desktop app via Electron or Steam |

---

## Portfolio Value

### Why This Project Demonstrates Senior Engineering Skills

MarketLab is not a CRUD app. It is a technically demanding system with:

### Real-Time Architecture
- SignalR hub managing concurrent simulation streams
- Stateful simulation sessions per player
- Sub-second tick delivery with ordered event application

### Event-Driven Systems
- Tick-driven simulation loop decoupled from the HTTP request cycle
- Domain events flowing through MediatR pipeline
- Scheduled background services with precise timing

### Financial Modelling
- Stochastic price generation (Geometric Brownian Motion or similar)
- Event impact model with configurable influence weights
- Composite scoring across multiple financial metrics (Sharpe, drawdown, diversification)

### AI Integration
- Structured prompting for post-game coaching
- AI as a market narrator (synthetic news generation)
- Prompt design that constrains AI output to consistent, scorable formats

### Rich Frontend Engineering
- Animated financial charts driven by real-time data
- Complex state management (portfolio, replay state, score, coach)
- Smooth replay experience at variable speeds
- Responsive, polished UI with a game-quality feel

---

*This document is the north star for MarketLab's design and development. Individual feature specs, technical designs, and sprint plans will link back to this manifesto.*
