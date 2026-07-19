---
status: DESIGN — proposed for review (not implemented)
created: 2026-07-18
related: "[[Session Types & Bot Seeding]]"
---

> [!abstract] What this is
> The **admin portal for authoring game-types**. An authenticated admin composes a
> `SessionDefinition` in the webapp — asset pool, policies, news waves, a cover image — and
> **publishes** it to the server, where it becomes a playable game-type (and, later, spins up its
> own leaderboard). This is the portal the News-CRUD work always pointed at: *"later this becomes
> the shock portal / game-type builder; the endpoints and row shape stay the same."*
>
> Sits on top of [[Session Types & Bot Seeding]] (definitions are data), [[News Delivery Modes]]
> (the news waves it selects), and feeds [[Player Bot Builder]] (which consumes published
> game-types). Publishing a game is, mechanically, **writing one `SessionDefinition` row + its
> assets + its fingerprints**.

# Admin Gametype Builder

---

## 1. Why & the shape of it

Game-types are already **data, not code** ([[Session Types & Bot Seeding]] §2) — a
`SessionDefinition` row bundling small policies. Today those rows are hand-seeded in `SeedData`.
The builder is the **write surface** over that same table: an admin fills a form, the server
validates + fingerprints it, and it appears in `GET /api/sessions/definitions` like any built-in.

The admin can publish **any number** of games. The mechanism mirrors the existing **News CRUD**
(`NewsController` → MediatR features → repository) exactly — a new
`SessionDefinitionsController` with the same shape, gated to admins.

---

## 2. Access & authorisation

- **Admin-authenticated.** The builder's write endpoints require an admin. JWT validation is
  already wired (bearer + SignalR `access_token`); the **role gate is a known open TODO** — the
  codebase carries `TODO(NEWS-AUTH)` / `TODO(USR-AUTH)`: *"add `[Authorize(Roles = "Admin")]`
  once JWT validation is wired."* The builder is the feature that finally needs it, so **wiring an
  `Admin` role claim is a prerequisite**, not a nice-to-have.

> [!todo] To Be Defined — Power users
> A future **power-user** tier may publish game-types without full admin rights (*"functionality
> not yet required"*). Loosely: a role between player and admin — can author and publish *their
> own* game-types (and maybe their own news events), but not touch others', not edit the global
> catalogue, perhaps capped in count or held in a "community" shelf separate from official
> challenges. Could lean on the same `[Authorize]` policy machinery with a `CanPublishGametypes`
> claim rather than a hard `Admin` role. Ownership (`SessionDefinition.AuthorUserId`), a
> moderation/publish state, and per-author quotas are the obvious unknowns. **Shelved until the
> admin path exists.**

---

## 3. What "publish" produces

| Builder control | Underlying data | State today |
|---|---|---|
| Name, description | `SessionDefinition.Name / Description` | ✅ exists |
| Time model, pacing, duration, seed | `SimSpanPerTickSeconds`, `TickRatePolicy` + `TickRateMs`, `DurationPolicy` + `TickBudget`, `SeedPolicy` + `FixedSeed`, `SimStartTime` | ✅ exists |
| **Asset pool** (N stocks, drag-drop) | a per-definition **`UniverseSpec`** | ⚠️ anticipated, not built |
| **News event waves** | `NewsPolicy` + selected catalogue events | 🟡 policy proposed ([[News Delivery Modes]]); selection new |
| **Global news waves** | — | ⛔ To Be Defined |
| **Backplate image** | `SessionDefinition.BackplateImageRef` + asset store | ⛔ storage undefined |
| Publish → fingerprints | `CatalogueHash` + `BaselineDigest` via headless warm-up | ✅ mechanism exists |
| Publish → leaderboard + stats | a leaderboard/stats record | ⛔ To Be Defined |
| **Starting cash** | `StartingCash` on definition + session snapshot | ⚠️ spec: [[Admin Gametype Builder — Portfolio Policy Extensions]] · [[Admin Gametype Builder — Tickets#AGB-15]] |
| **Max trades** | `MaxTrades` on definition + hub enforcement | ⚠️ spec: [[Admin Gametype Builder — Portfolio Policy Extensions]] · [[Admin Gametype Builder — Tickets#AGB-16]] |

---

## 4. The builder controls

### 4.1 Basics
Name, description, and the **policy form** — span (horizon), tick-rate policy + opening rate,
duration (unbounded / tick budget), seed policy (fixed vs random-per-run). These map 1:1 onto
existing `SessionDefinition` fields; the builder is just a typed UI over them. **Supported.**

### 4.2 Asset pool — "set the number of stocks" (drag & drop)

The admin composes the tradable universe: pick how many stocks, from which sectors, in what
order — a **drag-and-drop** board (a column per `MarketSector`, symbols dragged in).

- **Backing data:** a per-definition **`UniverseSpec`** — the selected `TradingSymbol`s (or
  admin-defined ones) in an explicit order. The engine already anticipates this: the
  `TradingSymbol` smart-enum notes *"per-definition universes later mean resolving a list like
  this from the DB / `SessionDefinition` instead of the static one."*
- **Status:** the *static* 12-symbol grid exists; **the per-definition universe is the piece to
  build.** The drag-drop UI is new; the backend is a well-anticipated extension.

> [!warning] The asset pool is a fingerprint input
> Declaration/selection **order is determinism-critical** — seeded streams are derived per
> symbol/sector in order, so the chosen set *and its order* re-fingerprint the scenario (exactly
> like editing the news catalogue). Changing the pool ⇒ a different `BaselineDigest`. The pool
> must therefore be locked into the digest at publish (§4.7). Admin-defined *new* symbols (custom
> tickers/sectors) are a natural extension — their identity strings just join the stream hash.

### 4.3 News event waves

Choose **which** catalogue events this game can draw and **how they arrive** — the delivery mode
and wave cadence from [[News Delivery Modes]] (`Open Random` / `Turn-Based` / `None`), plus the
sector catalogue subset in scope.

- **Backing data:** the proposed **`NewsPolicy`** (mode + schedule) + a selected set of
  `NewsEvent`s (or "all in sector X"). The catalogue + its hash already exist; the selection and
  policy are the new surface.
- **Status:** 🟡 depends on [[News Delivery Modes]] landing; the catalogue CRUD it selects from is
  ✅ live.

### 🚧 TODO — 4.4 Global news event waves #todo

> [!todo] To Be Defined — Global news waves *(not yet supported by backend)*
> Today every shock is **sector-scoped** — it hits one sector and flows out via coefficients.
> A **global wave** would be a *market-wide* event that hits **everything at once**: the macro
> layer — rate decisions, a recession bell, a black-swan crash, a broad euphoria. Loosely, this
> could be a **second catalogue** of global templates with a flow vector across *all* sectors
> (or a simple market beta), scheduled on their own cadence independent of the per-sector waves —
> imagine a Turn-Based game where most turns bring sector news but every Nth turn detonates a
> global event that reprices the whole board and forces real portfolio decisions. Open unknowns:
> whether it's a distinct entity or a `Scope: Sector | Global` flag on `NewsEvent`; how a global
> event composes with a simultaneous sector shock (add? dominate?); how it threads the anchor and
> the determinism streams. **Backend has no notion of this yet — stub only.**

### 4.5 Backplate image

The admin uploads a **cover/background image** for the game-type — the art behind its card in the
lobby and (optionally) the session backdrop.

- **Backing data:** a `BackplateImageRef` on the definition pointing at a stored asset.
- **Status:** ⛔ **no blob/asset storage exists yet.** Purely cosmetic → it is a *presentation*
  input and must **never** touch the `BaselineDigest` (same rule as tick rate / pause pacing —
  the fingerprint is engine-only).

> [!todo] To Be Defined — Image asset storage
> Where the bytes live is undefined. Loosely: a small upload endpoint that validates
> type/size/dimensions, stores to disk or blob storage (Azure Blob is already an indirect
> dependency via `Azure.Identity`), and returns a stable ref the definition holds; the client
> shows a live preview. A data-URI-in-DB shortcut would work for a first cut but bloats rows.
> Content limits, moderation of uploaded art (esp. for power users), and CDN/caching are the
> unknowns. Cosmetic, so it can trail the functional build.

### 4.6 "Set it" — publish

Publishing writes the `SessionDefinition` and, for a **fixed-seed** game, runs the **headless
warm-up** (the pure `Step()` stepper the golden-master tests already use) to compute and store:

- **`CatalogueHash`** — pins the news catalogue (and, extended, the universe + news selection)
  the game was authored against, so later edits *expose* drift instead of silently corrupting a
  leaderboard.
- **`BaselineDigest`** — the tick-stream fingerprint of the untouched run; the fairness proof
  that every player faces the identical market.

This is a real, load-bearing step of "publish," and the mechanism **exists** — the builder just
drives it and surfaces the resulting digest (a nice "preview this scenario" affordance before
committing). **Supported mechanism; new write endpoint + feature needed.**

### 🚧 TODO — 4.7 On publish — leaderboard & stats init #todo

> [!todo] To Be Defined — Leaderboard + stats initialisation *(not yet supported by backend)*
> Setting a game *should* also stand up its **leaderboard and stats**. Scoring is still
> design-only ([[Scoring Policy & Leaderboards]] — `ScoringPolicy`, `ChallengeRun` w/ `ActionLog`
> for anti-cheat re-derivation, leaderboard-as-a-query). Loosely, publish would create a
> **leaderboard record keyed to `(definitionId, baselineDigest)`** — binding the board to the
> exact fingerprinted scenario, so a later edit that changes the digest **forks a fresh board**
> rather than mixing incomparable runs — plus a stats shell (participants, runs, best/median
> return, distribution) that fills as `ChallengeRun`s land. Whether the board is a materialised
> entity or purely a query over runs, how global-wave games are scored, and how power-user boards
> are namespaced are all open. **Prerequisite: the scoring/`ChallengeRun` layer, which isn't
> built. Stub only.**

---

## 5. Where it lives (code map)

| Piece | Home | New? |
|---|---|---|
| `SessionDefinitionsController` (admin CRUD + publish), `[Authorize(Roles="Admin")]` | API | new (mirrors `NewsController`) |
| `Create/Update/Publish SessionDefinition` features | Application/Features/Sessions | new (mirrors News features) |
| `SessionDefinition` extensions: `UniverseSpec`, `NewsPolicy`, `BackplateImageRef`, `AuthorUserId?` | Domain + migration | new columns |
| Publish pipeline: headless warm-up → `CatalogueHash` + `BaselineDigest` | Application/Simulation (existing stepper) | ✅ reuse |
| Per-definition universe resolution (replace static `TradingSymbol.All`) | Application/Simulation | ⚠️ anticipated |
| Image upload/store | API + Infrastructure | ⛔ TBD |
| Leaderboard/stats init hook | Application (post-publish) | ⛔ TBD |

> [!note] One consistent rule threads all of it
> **Engine inputs are fingerprinted; presentation is not.** Asset pool, policies, and news
> schedule shape the market → they go into the digest. Name, description, and backplate image are
> cosmetic → they never do. This is the same span-vs-tick-rate / arrival-vs-pacing line the rest
> of the system already draws.

---

## 6. Frontend

- **Admin-only route** (guarded on the `Admin` role) — a builder page: basics form, the
  drag-drop **asset-pool board** (sector columns), the **policy panel** (span/rate/duration/seed),
  the **news-wave picker** (mode + cadence + catalogue subset), the **image uploader** with live
  preview, and **Publish**.
- **Dry-run preview:** trigger the headless warm-up and show the resulting `BaselineDigest` +
  a sample opening tape *before* committing — "this is the exact market players will face."
- **Publish → confirmation:** the new game appears in the lobby list immediately (it's just
  another `definitions` row); if the leaderboard hook exists, its empty board is shown too.
- Styled per [[Style Guide]] — teal accents, dashed drop-zones for the asset board.

---

## 7. Consolidated "To Be Defined"

| Item | Why stubbed | Sketch |
|---|---|---|
| **Global news waves** | no backend notion | market-wide macro events; second catalogue or `Scope` flag; own cadence (§4.4) |
| **Leaderboard + stats on publish** | scoring layer unbuilt | board keyed to `(definitionId, baselineDigest)`; forks on digest change (§4.7) |
| **Power users** | not yet required | sub-admin publish rights via a claim; ownership + quotas + moderation (§2) |
| **Image asset storage** | no blob store | upload endpoint + validation + stable ref; cosmetic, non-fingerprinted (§4.5) |
| **Per-definition universe** | static grid only today | `UniverseSpec` resolved from DB; order is a fingerprint input (§4.2) |

---

## 8. Open questions for review

1. **Build order** — admin-role gate + `SessionDefinition` CRUD + per-definition universe are the
   functional core; image + leaderboard are add-ons. Confirm that sequencing?
2. **Asset pool scope for v1** — select from the existing 12 symbols only, or allow admin-defined
   *new* tickers/sectors from the start (bigger determinism + seeding surface)?
3. **Custom seeds** — does the admin set the fixed seed explicitly, or does publish draw + pin one
   and just show the resulting digest?
4. **Catalogue subset vs whole** — can a game restrict which news events are in scope, or does it
   always use the full sector catalogue (simpler hash story)?
5. **Editing a published game** — immutable-after-publish (edits = a new version/row, cleanest for
   leaderboards) vs in-place edit that forks the board on digest change?
