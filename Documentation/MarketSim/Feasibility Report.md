# MarketLab — Feasibility Report & Delivery Estimate

> Written: **2026-06-26**
> Based on: [[MarketLab Manifesto]], [[Project Status]]

> [!note] Point-in-time estimate against the founding vision. The **Phase 2 historical-replay
> expansion it prices was since dropped from the spec** (2026-07-15) — the shipped simulation
> is procedural, with players trading in the bots' shared books ([[Core Simulation]]).

---

## Summary Verdict

**Highly feasible.** The architecture is sound, the technology choices are well-matched to the problem, and the scope is well-defined. The risk is not "can this be built" — it can — but rather scope creep and the temptation to build all five phases before anything is playable.

The correct strategy is **ruthless vertical slicing**: get one complete game loop working end-to-end before expanding.

---

## What Already Exists

The project is not starting from zero. The backend skeleton is in good shape:

| Component | Status |
|-----------|--------|
| Clean architecture (4-project solution) | Done |
| Domain entities: User, Role, RefreshToken | Done |
| MediatR pipeline + FluentValidation behaviour | Done |
| EF Core + LocalDB + migrations | Done |
| JWT auth + refresh token pattern | ~80% done |
| React + Vite + TypeScript frontend | Scaffolded, not wired |

The auth layer needs roughly **2–3 more sessions** to close out (PasswordHasher, LoginInteractor, refresh endpoint, JWT validation middleware). That work is already planned in Project Status.

---

## Phase-by-Phase Feasibility Assessment

### Phase 1 — MVP: Historical Challenge

**Feasibility: High**

This is the core of the product and the one that proves the concept. Every piece of this is standard software engineering — no exotic dependencies, no external data costs if you seed your own historical prices.

**Key engineering tasks:**

| Task | Complexity | Notes |
|------|-----------|-------|
| Simulation engine (tick loop, price advancement) | Medium | Stateful background service; well-understood pattern |
| Portfolio engine (positions, P&L, strategies) | Medium | Pure domain logic; highly testable |
| Event engine (scheduled events per scenario) | Medium | Simple scheduler; events are data, not code |
| Historical price data (seeded or fetched) | Medium | Can start with hand-authored seed data for 3–5 scenarios |
| SignalR hub for real-time tick delivery | Low–Medium | SignalR is already in the stack decision |
| Composite score calculation | Low | Arithmetic; well-defined inputs |
| React replay UI (animated charts, news feed) | High | The hardest frontend task — chart animation at variable speed |
| Portfolio builder UI | Medium | Relatively standard form UI |
| End-of-game summary screen | Low | Straightforward data display |

**Estimated delivery: 8–12 weeks** of consistent part-time work (evenings/weekends), or **4–6 weeks** full-time.

---

### Phase 2 — Historical Replay Expansion

**Feasibility: High**

This is additive — more scenarios, more assets, more strategies. No architectural changes required; the Phase 1 engine just gets more data and more configuration options.

**Key additions:**

- Expand scenario seed data (more years, more sectors)
- Asset universe expansion (ETFs, commodities, bonds)
- Full news timeline with coach annotations
- Bronze / Silver / Gold tier calculation
- XP system and achievement tracking (new DB tables, simple logic)

**Estimated delivery: 4–6 weeks** on top of Phase 1.

---

### Phase 3 — AI Coach

**Feasibility: High**

The AI coaching use case is a near-perfect fit for a language model. The input is structured (player decisions, portfolio metrics, event reactions), the output is bounded (3–5 coaching observations), and quality can be improved iteratively through prompt refinement without touching application code.

**Key tasks:**

| Task | Complexity | Notes |
|------|-----------|-------|
| Structured prompt design | Low–Medium | Needs careful templating; prompt engineering work |
| Anthropic API integration | Low | Standard HTTP client; well-documented SDK |
| Coach panel UI | Low | Expandable card list; no real-time requirements |
| Response parsing + formatting | Low | Guide the model to return structured JSON |

**Risk:** Latency. Post-game coach analysis is fine to be 2–5 seconds. If you want live coaching during replay, that is a harder problem — avoid for now.

**Estimated delivery: 2–3 weeks** on top of Phase 2.

---

### Phase 4 — AI Market (Synthetic Markets)

**Feasibility: Medium**

This mode is achievable but requires more careful design than Phases 1–3. The challenge is not the AI calls — those are straightforward — but ensuring the synthetic market *feels coherent*. Random AI-generated news without a world model can produce contradictory events.

**Key tasks:**

| Task | Complexity | Notes |
|------|-----------|-------|
| Procedural company generation | Medium | Define attribute schema; seed with AI or hand-craft templates |
| AI news generation pipeline | Medium | Prompt must include company state + market context |
| Misleading news mechanic | Low | Flag a subset of events as unreliable; expose in hindsight |
| Stochastic price model (GBM or similar) | Medium | Well-documented in financial literature; not novel |
| Per-run uniqueness guarantee | Low | Seed randomness from scenario seed |

**Risk:** AI API costs at scale. Each run generates multiple AI news events. Budget per run: roughly 5–15 API calls. Fine for a personal project or small user base; worth monitoring if it grows.

**Estimated delivery: 4–6 weeks** on top of Phase 3.

---

### Phase 5 — Fund Manager Career Mode

**Feasibility: Medium–High**

This is a larger feature but not a technically difficult one. The simulation engine already exists; career mode is a layer above it that tracks state across multiple runs and introduces client constraints.

**Key tasks:**

| Task | Complexity | Notes |
|------|-----------|-------|
| Season/quarter progression data model | Medium | New entities: Career, Season, Client, Objective |
| Objective evaluation engine | Medium | Evaluate portfolio metrics against client constraints end-of-season |
| Reputation and AUM system | Low | Simple numeric progression with unlock thresholds |
| Career history UI | Medium | Multi-season dashboard; charts across time |

**Estimated delivery: 5–7 weeks** on top of Phase 4.

---

## Overall Timeline

Assuming consistent part-time work (~10–15 hours/week):

| Phase | Content | Estimated Duration | Cumulative |
|-------|---------|-------------------|------------|
| **Auth closeout** | Finish login, refresh, JWT validation | 1–2 weeks | ~2 weeks |
| **Phase 1** | MVP: Historical Challenge, full game loop | 8–12 weeks | ~14 weeks |
| **Phase 2** | Expanded scenarios, XP, achievements | 4–6 weeks | ~20 weeks |
| **Phase 3** | AI Coach | 2–3 weeks | ~23 weeks |
| **Phase 4** | AI Market / Synthetic mode | 4–6 weeks | ~29 weeks |
| **Phase 5** | Career Mode | 5–7 weeks | ~36 weeks |
| **Stretch Goals** | Scenario editor, multiplayer, community | Open-ended | — |

**Full vision: approximately 9 months** of part-time work, or **4–5 months** full-time.

**A demo-ready Phase 1 MVP is achievable in 3–4 months** part-time from today.

---

## Risk Register

| Risk | Likelihood | Impact | Mitigation |
|------|-----------|--------|------------|
| Historical price data sourcing | Medium | High | Seed 3–5 hand-authored scenarios for MVP; defer live data ingestion |
| Replay animation complexity | Medium | Medium | Use a proven charting library (lightweight-charts); scope animation to essentials first |
| Scope creep into all phases before Phase 1 ships | High | High | Enforce "nothing moves to Phase 2 until Phase 1 is playable end-to-end" |
| AI coach response quality | Low | Medium | Prompt iteration is fast; degrade gracefully if model returns unexpected format |
| AI API costs (Phase 4+) | Low | Low | Personal/portfolio scale; monitor usage; add per-run caching |
| SignalR state management complexity | Medium | Medium | Keep simulation state server-side; client is view-only; use hub groups for isolation |
| Frontend chart performance at high tick rates | Low | Medium | Throttle SignalR events to ~10fps UI updates regardless of simulation speed |

---

## Recommendations

**1. Finish auth first.** The 3–4 remaining auth tasks are blocking everything else and should take less than a week. Close them out before starting the simulation engine.

**2. Build the simulation engine before any UI.** Write the tick loop, portfolio engine, and event engine as pure domain/application layer code with unit tests. A working simulation that outputs events to a console is more valuable than a beautiful UI with no data.

**3. Use hardcoded seed data for Phase 1.** Don't block Phase 1 on a data ingestion pipeline. Hand-author 3 scenarios (2008, COVID, Dot-com) with ~50 price points each and ~5 events each. That's enough to validate the loop.

**4. Treat the replay chart as a milestone, not a starting point.** The animated replay UI is the most impressive visual element but not the most important engineering task. Build the scoring screen first — it validates the simulation model.

**5. Phase 3 (AI Coach) is the highest ROI addition.** It requires minimal engineering effort (a few days) but dramatically increases the educational and portfolio value of the product. Don't let it slip to the end of the roadmap.

---

## Portfolio Value Assessment

This project, completed to Phase 3, demonstrates:

| Skill | Evidence |
|-------|---------|
| Real-time systems | SignalR hub, tick-driven simulation, live chart updates |
| Event-driven architecture | MediatR pipeline, domain events, background services |
| Clean architecture | 4-project layered solution, strict dependency rule |
| Financial domain modelling | Stochastic pricing, portfolio mechanics, composite scoring |
| AI integration | Structured prompting, post-game coaching, response parsing |
| Frontend engineering | Real-time data visualisation, complex state, animated charts |
| Full-stack delivery | End-to-end ownership from domain model to polished UI |

This is a **senior-engineer-level portfolio piece** that is genuinely difficult to replicate. Most developers cannot point to a project with real-time simulation, financial modelling, and AI coaching in the same codebase.

---

*This report should be revisited at the end of each phase. Estimates will sharpen as Phase 1 scope becomes concrete.*
