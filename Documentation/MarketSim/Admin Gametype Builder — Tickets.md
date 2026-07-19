---
status: v1 SHIPPED — AGB-1/2/3/5/6/7/8/10/11 + news picker (AGB-4/9 v1) + portfolio policies (AGB-15/16) all MERGED to main; remaining = AGB-12/13/14 stubs + AGB-3b
created: 2026-07-18
updated: 2026-07-19
related: "[[Admin Gametype Builder]], [[Backend Gameplay Extensibility Review]], [[Admin Gametype Builder — Portfolio Policy Extensions]]"
---

# Admin Gametype Builder — Ticket Breakdown

Full-implementation breakdown of [[Admin Gametype Builder]]. Sequenced per the design doc's
own build-order (§8 Q1): **auth gate → definition CRUD → per-definition universe → publish**
is the functional core; **image + leaderboard + global waves + power users** are add-ons/stubs.

Mechanism it mirrors: `NewsController` → MediatR features (`InputPort`/`Interactor`/`Validator`)
→ repository. One consistent rule everywhere: **engine inputs are fingerprinted, presentation is not.**

Legend: 🟢 ready · 🟡 blocked on another design landing · ⛔ stub / TBD (backend has no notion yet)

> See [[Backend Gameplay Extensibility Review]] for a 2026-07-18 codebase audit mapping these
> tickets to engine seams, hardcoded gaps, and recommended extension workflows.

---

## Epic A — Auth prerequisite

### AGB-1 · Admin role claim + `[Authorize(Roles="Admin")]` policy 🟢
The builder is the feature that finally needs the role gate the codebase has been deferring.
- Add an `Admin` role claim to the issued JWT (`JwtTokenIssuer`) and confirm it flows on both the
  HTTP bearer and the SignalR `access_token` paths.
- Register an authorization policy and apply `[Authorize(Roles="Admin")]`.
- **Resolve the standing TODOs while here:** `TODO(NEWS-AUTH)` on `NewsController` and
  `TODO(USR-AUTH)` — gate the existing admin-only write endpoints too, not just the new one.
- Seed/assign at least one admin user for dev.
- **Files:** `JwtTokenIssuer.cs`, `Program.cs` (policy registration), `NewsController.cs`,
  user/role entities + `SeedData`.
- **AC:** a non-admin JWT gets `403` on `NewsController` writes and (once built) the definition
  writes; an admin passes. Existing player flows unaffected.
- **Blocks:** AGB-2, AGB-11. **Depends on:** nothing (JWT validation already wired).

---

## Epic B — Definition write surface (backend core)

### AGB-2 · `SessionDefinitionsController` + Create/Update features 🟢
The write surface over the table that today is hand-seeded in `SeedData`.
- New `SessionDefinitionsController` (admin-gated) mirroring `NewsController` shape.
- `CreateSessionDefinition` / `UpdateSessionDefinition` MediatR features
  (`InputPort` + `Interactor` + `Validator`) mapping 1:1 onto existing `SessionDefinition` fields:
  Name, Description, `SeedPolicy`+`FixedSeed`, `SimSpanPerTickSeconds`, `TickRatePolicy`+`TickRateMs`,
  `DurationPolicy`+`TickBudget`, `SimStartTime`.
- Extend `SessionDefinitionRepository` with add/update (read side already exists via
  `GetSessionDefinitionsInteractor`).
- Validation: policy-field ranges, span > 0, tick-rate within server clamps, budget required when
  `DurationPolicy = TickBudget`, `FixedSeed` required when `SeedPolicy = Fixed`.
- **Note:** create/update **without** publish leaves fingerprints null (draft); AGB-5 computes them.
- **AC:** an admin can POST a basics-only definition and see it in `GET /api/sessions/definitions`.
- **Depends on:** AGB-1.

### AGB-3 · Per-definition universe (`UniverseSpec`) 🟢
Replace the static 12-symbol grid with a definition-resolved universe — the well-anticipated
extension the `TradingSymbol` smart-enum comments already call out.
- Domain: a `UniverseSpec` on `SessionDefinition` — an **explicitly ordered** list of symbols
  (code + sector). EF migration (owned collection or JSON column).
- Engine: replace `TradingSymbol.All` iteration in `SessionMarket` (and any peers in
  `MarketSimulation`) with a resolver that reads the definition's universe, falling back to the
  static grid when none is set (back-compat for existing seeded rows).
- **⚠️ Fingerprint-critical:** selection **and order** are determinism inputs — they feed
  per-symbol/per-sector seeded streams, so they MUST fold into `CatalogueHash`/`BaselineDigest`
  (AGB-5). Add a determinism test: same spec ⇒ same digest; reordered spec ⇒ different digest.
- **v1 scope decision (design §8 Q2):** *Recommended* — v1 selects from the existing 12 symbols
  only; **admin-defined new tickers/sectors** is a separate later ticket (AGB-3b) since it enlarges
  the seeding/determinism surface.
- **AC:** a definition with a 6-symbol subset runs a session containing exactly those 6, in order;
  golden-master tests still green.
- **Depends on:** AGB-2. **Blocks:** AGB-5, AGB-8.

### AGB-3b · Admin-defined custom symbols/sectors 🟡 *(later, optional for v1)*
Allow authoring **new** tickers/sectors beyond the static grid; their identity strings join the
stream hash. Deferred unless v1 needs it. **Depends on:** AGB-3.

### AGB-4 · `NewsPolicy` on the definition + catalogue selection 🟡
- Domain: add `NewsPolicy` (Mode `OpenRandom | TurnBased | None` + schedule fields per
  [[News Delivery Modes]] §3) columns + migration.
- A per-definition **selected news set** (chosen `NewsEvent`s or "all in sector X").
- Schedule fields are **engine inputs → into the digest**; delivery pacing is hub-only → not.
- **Catalogue-subset decision (design §8 Q4):** *Recommended* — support "whole sector catalogue"
  in v1 (simplest hash story); explicit event subset is a fast-follow.
- **AC:** a definition persists a mode + schedule; `None` and `OpenRandom` round-trip; digest
  reflects the schedule.
- **Depends on:** AGB-2 **and** the [[News Delivery Modes]] engine work landing (the `NewsPolicy`
  → arrival-schedule wiring). Blocked until that policy exists in the engine.

### AGB-5 · Publish pipeline — warm-up → `CatalogueHash` + `BaselineDigest` 🟢
The load-bearing step of "publish." The mechanism exists (the pure `Step()` stepper the
golden-master tests drive via `RunBaseline`); the builder just drives it.
- `PublishSessionDefinition` feature: for a **fixed-seed** definition, run the headless warm-up
  over the definition's resolved universe + news schedule, compute and store `CatalogueHash`
  (pins catalogue + universe + news selection) and `BaselineDigest`.
- **Dry-run preview endpoint:** compute-and-return the digest + a sample opening tape **without**
  persisting — powers the "preview this scenario before committing" affordance (AGB-10).
- Random-per-run definitions skip digest (nothing to pin) but still validate.
- **Editing-a-published-game decision (design §8 Q5):** *Recommended* — **immutable after publish**;
  an edit that changes any fingerprinted input creates a new version/row (cleanest for leaderboards,
  and lets AGB-12's board key stay stable). Enforce in the Update feature.
- **AC:** publishing a fixed-seed definition stores a stable digest; re-publishing the identical
  inputs reproduces it byte-for-byte; changing the universe/seed/news-schedule changes it; the
  dry-run endpoint returns the same digest it would persist.
- **Depends on:** AGB-3 (and AGB-4 if news schedule is in scope for the digest).

---

## Epic C — Frontend builder

### AGB-6 · Admin-only route + builder shell 🟢
Route guarded on the `Admin` role; page scaffold with the section layout (basics, policy panel,
asset board, news picker, image, publish). Styled per [[Style Guide]] (teal accents).
**Depends on:** AGB-1.

### AGB-7 · Basics + policy panel 🟢
Typed form over Name/Description + span/tick-rate/duration/seed. Wires to AGB-2 endpoints.
**Custom-seed decision (design §8 Q3):** *Recommended* — admin may set a fixed seed explicitly OR
leave it blank and let publish draw+pin one, surfacing the resulting digest. **Depends on:** AGB-2, AGB-6.

### AGB-8 · Asset-pool drag-drop board 🟢
Column-per-`MarketSector`, symbols dragged in, explicit order captured → `UniverseSpec`. Dashed
drop-zones per [[Style Guide]]. **Order matters** — surface a subtle "order affects the scenario"
cue. **Depends on:** AGB-3, AGB-6.

### AGB-9 · News-wave picker 🟡
Mode selector (`OpenRandom`/`TurnBased`/`None`) + cadence fields + catalogue-subset selection →
`NewsPolicy`. **Depends on:** AGB-4, AGB-6.

### AGB-10 · Dry-run preview + publish flow 🟢
"Preview scenario" button → calls AGB-5 dry-run, shows `BaselineDigest` + sample opening tape;
"Publish" → commit; new game appears in the lobby list immediately (just another `definitions` row).
Confirmation view (and the empty leaderboard once AGB-12 exists). **Depends on:** AGB-5, AGB-7.

---

## Epic D — Add-ons & stubs

### AGB-11 · Backplate image storage + uploader ✅ IMPLEMENTED *(cosmetic, non-fingerprinted)*
- Backend: an upload endpoint validating type/size/dimensions, storing to disk/blob (Azure Blob
  is already an indirect dep via `Azure.Identity`), returning a stable ref; `BackplateImageRef`
  column on the definition. Data-URI-in-DB acceptable for a first cut but flagged as row-bloat.
- Frontend: uploader with live preview.
- **Hard rule:** presentation only — `BackplateImageRef` MUST NOT touch `BaselineDigest`.
- **AC:** an uploaded image renders on the lobby card; publishing with/without it yields the
  **same** digest. **Depends on:** AGB-2. Can trail the functional build.

### AGB-12 · Leaderboard + stats init on publish ⛔ *(TBD — depends on unbuilt scoring layer)*
On publish, stand up a leaderboard record keyed to `(definitionId, baselineDigest)` (so a
digest-changing edit forks a fresh board) + a stats shell that fills as `ChallengeRun`s land.
**Prerequisite:** the scoring/`ChallengeRun` layer ([[Scoring Policy & Leaderboards]]), which
isn't built. **Stub only** until then.

### AGB-13 · Global news waves ⛔ *(TBD — no backend notion)*
Market-wide macro events hitting all sectors at once (second catalogue or a `Scope: Sector|Global`
flag on `NewsEvent`, own cadence). Open: composition with simultaneous sector shocks, anchor +
determinism threading. **Stub only.**

### AGB-14 · Power-user publish tier ⛔ *(TBD — not yet required)*
Sub-admin tier that can author/publish *their own* game-types via a `CanPublishGametypes` claim
rather than hard `Admin`. Needs `SessionDefinition.AuthorUserId`, a moderation/publish state, and
per-author quotas. **Shelved until the admin path (AGB-1..10) exists.**

---

## Epic E — Portfolio policies (player-layer knobs)

Extension spec: [[Admin Gametype Builder — Portfolio Policy Extensions]].

> [!success] Epic E shipped 2026-07-19 (PR #2)
> AGB-15 and AGB-16 are implemented front-to-back and merged. One deliberate deviation from
> the specs below: the trade cap applies to **BUYS ONLY** — sells (incl. stop-loss /
> take-profit) are never blocked and never counted, so a capped player can always exit
> positions. Counter lives in-memory on `SessionPortfolioState`, is re-seeded from the
> `PlayerOrders` log on restart, and streams as `tradesUsed / maxTradesPerRun` on every
> `PortfolioUpdate`. Bounds: cash $1k–$10M, cap 1–100k.

### AGB-15 · Per-definition starting cash ✅ IMPLEMENTED
Replace hardcoded `PortfolioDefaults.StartingCash` with a `SessionDefinition` / `TradingSession`
snapshot field; hub opens portfolios at the resolved bankroll.
- Domain + migration: `StartingCash decimal(18,2)` default `100_000` on definition; snapshot on
  `TradingSession`.
- `StartSessionInteractor` copies definition → session; `JoinSessionResponse` / hub config exposes
  it; `RegisterPortfolioAsync` passes snapshot to `GetOrCreateAsync`.
- Create/Update definition: InputPort + Validator (range `1_000` … `10_000_000`).
- Builder: currency field on policy panel ([[Admin Gametype Builder — Tickets#AGB-7]]).
- **Not fingerprinted** — player-layer only; golden-master tests unchanged.
- **AC:** two runs of the same definition give every joiner the configured bankroll; rejoin does
  not reset cash; legacy rows migrate at `$100,000`.
- **Depends on:** AGB-2. **Blocks:** AGB-12 (scoring needs starting cash on definition).

### AGB-16 · Max allowable trades ✅ IMPLEMENTED *(as a buy-only cap — see Epic E note)*
Cap completed player trades per run (`MaxTrades int?`, null = unlimited).
- Domain + migration + session snapshot (same pattern as AGB-15).
- **Count rule (v1):** terminal `Filled` + `PartiallyFilled` rows in `PlayerOrders`; cancelled /
  rejected / working do not count ([[Admin Gametype Builder — Portfolio Policy Extensions]] §4).
- Enforce in `PlaceOrder` before queueing; stop/take-profit fills respect cap; optional in-memory
  counter on `SessionPortfolioState` to avoid per-order DB reads.
- Builder: optional integer on policy panel; trade ticket shows `n / max` and disables at cap.
- **Not fingerprinted.**
- **AC:** at cap, hub returns clear `HubException`; under cap, orders flow normally; frontend
  shows remaining trades.
- **Depends on:** AGB-15 (same builder panel slice; can ship in parallel).

---

## Decisions needed before/within tickets (design §8)
1. **AGB-3** v1 asset pool: existing 12 symbols only *(recommended)* vs custom tickers from day one.
2. **AGB-4** news scope: whole sector catalogue *(recommended)* vs per-event subset.
3. **AGB-7/5** seed: admin sets fixed seed vs publish draws+pins one (recommend: allow both).
4. **AGB-5** published-game editing: immutable → new version *(recommended)* vs in-place fork-on-change.

## Suggested delivery order
`AGB-1 → AGB-2 → AGB-3 → AGB-5 → AGB-6 → AGB-7 → AGB-8 → AGB-10` = shippable v1 (basics + universe +
publish + preview, Open-Random/None news via defaults). Then AGB-4/AGB-9 (once News Delivery Modes
lands), AGB-11 (image), and the AGB-12/13/14 stubs as their prerequisites arrive.
