---
status: DESIGN + ticket breakdown — ready to build (backend seams already exist)
created: 2026-07-19
related: "[[Admin Gametype Builder]], [[News Delivery Modes]], [[Scoring Policy & Leaderboards]], [[Project Status]]"
---

> [!abstract] What this is
> The player-facing half of the gametype system: a **lobby** that lists published
> game-types and lets a player **start a run of one** (or rejoin the run they already own),
> replacing the bare "+ Start Session / paste-an-id" bar as the way into the game. The admin
> builder authors definitions ([[Admin Gametype Builder]]); this is where they become
> playable.
>
> [!important] NOT a multiplayer lobby (decision 2026-07-19)
> "Lobby" here means a **catalogue of game-types**, not a room of players. Every Play click
> creates a **fresh, private session for that player** (`StartSession(definitionId)`) — or
> re-enters the run they already own via `RejoinSessionId`. Players are never listed,
> matched, or placed into someone else's session. Multiplayer live sessions remain a
> possible LATER feature (§4); the join-by-id affordance survives only as a manual
> debug/spectate path.

# Game Lobby — Joining Defined Sessions

---

## 1. Why now

Everything below the surface already exists — this feature is mostly **wiring the front
door**:

- `POST api/sessions/start` takes an optional **`DefinitionID`** and snapshots the
  definition's policies onto the run (`SessionRunResolver`). The frontend just never sends
  one — every session today is ad-hoc free play.
- `GET api/sessions/definitions` is the **public catalogue**: name, description, backplate
  art ref, seed/duration policy, universe, news mode, starting cash, max buys — everything a
  lobby card needs. (Fixed seed and sim start stay admin-only by design.)
- The **one-active-session policy** (`UserActiveSessionRegistry`) plus
  `StartSessionResponse.RejoinSessionId` already implement "you have a run open — rejoin or
  close it": the client re-enters the existing run instead of forking a second one.
- `JoinSession(sessionId)` remains the spectate/shared path (paste an id, watch or trade in
  someone's session).

## 2. The flow

```
Lobby page (public)
├─ Game-type cards: backplate art · name · description · policy chips
│    (seeded/random · tick budget or endless · news mode · starting cash · max buys)
├─ [Play]      → StartSession(definitionId)
│    ├─ fresh run        → navigate to the dashboard with the new session id
│    └─ RejoinSessionId  → "You have a run in progress" → [Rejoin] / [Dismiss & start new]
├─ [Free Play] → StartSession(null)  (the current ad-hoc behaviour, now one card among many)
└─ [Join by id]→ the existing JoinSession path, demoted to a secondary affordance
```

- **Anonymous** users can browse the lobby and spectate by id, but **Play requires login**
  (a run without a portfolio is pointless; the CTA flips to "Sign in to play").
- **Dismiss & start new**: there is no server "close session" verb yet — dismissing means the
  client abandons the old run (last-subscriber teardown already stops the market; the
  registry ref-count releases on disconnect). If a stronger guarantee is wanted, GL-5 adds an
  explicit leave endpoint.
- Seeded challenges surface their **baseline digest** on the card detail ("verifiably
  identical run #A3F2…") — the fairness story becomes visible exactly where players commit
  to a run, and it is the hook [[Scoring Policy & Leaderboards]] will hang the board on.

## 3. Tickets

- **GL-1 · Catalogue read on the frontend** 🟢 — typed fetch of the public definitions list
  (types largely exist from the admin list page; reuse `SessionDefinition` + `BackplateUrl`
  helper). No backend work.
- **GL-2 · Lobby page** 🟢 — public route (likely `/play`): responsive card grid styled per
  [[Style Guide]] (backplate art with the hatch-card fallback, teal policy chips), a Free
  Play card, and the join-by-id affordance moved into a quiet corner. Card detail view or
  flip for description + digest.
- **GL-3 · Start-from-definition wiring** 🟢 — `StartSession(definitionId)` from the card CTA;
  thread the session id into the existing dashboard flow (`useSessionJoin` grows a
  `startDefinition(definitionId)`; `Experimental`'s session bar shows the game-type name from
  `StartSessionResponse.DefinitionName` instead of a bare GUID).
- **GL-4 · Rejoin/dismiss ceremony** 🟢 — when `RejoinSessionId` comes back, an interstitial:
  rejoin (default) or dismiss-and-start-new (start again after the registry clears). The
  backend halves are done; this is UI + one retry.
- **GL-5 · Explicit leave (optional hardening)** 🟡 — a `LeaveSession` hub call (or REST
  verb) that releases the caller's registry entry immediately instead of waiting for
  disconnect teardown, making "Dismiss" deterministic under flaky connections. Decide during
  GL-4 whether the disconnect path is reliable enough to skip this.
- **GL-6 · Dashboard identity** 🟢 (polish) — the running session header shows game-type
  name + backplate accent; a tick-budget run shows remaining ticks/turns (pairs with the
  TurnBased readout in [[News Delivery Modes]] §10).

Suggested order: GL-1 → GL-2 → GL-3 → GL-4 (ship), then GL-5/6 as follow-ups. No migrations,
no digest impact anywhere — this feature never touches the engine.

## 4. Doors deliberately left open

- **Leaderboard on the card** — the board keyed `(definitionId, baselineDigest)` lands here
  when the scoring layer exists (AGB-12 / [[Scoring Policy & Leaderboards]]).
- **Multiplayer lobbies** — "open runs you can join" listing; needs a session directory +
  privacy flags, not designed yet.
- **Power-user publishing** (AGB-14) — the lobby is where author attribution would surface.
