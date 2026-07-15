# MarketLab — Project Status

> Living status note. Last updated: **2026-07-15**
> Related: [[Core Simulation]] · [[Architecture - Skeleton Core.canvas]]

## Snapshot

**A financial decision-making game**: players join live simulated sessions (12 instruments,
250 bots per book, procedural news shocks) and trade **in** the shared market — real impact,
seeded challenges with a verifiably identical baseline, scoring/leaderboards next. The
original "historical replay platform" framing is retired: replays are out of the spec
(2026-07-15); tick-stamped journals exist for scoring and audit. Local-first, built to host
globally later. Canonical engine description: [[Core Simulation]].

## Where things stand (2026-07-15)

- **Done:** auth (JWT + refresh, SignalR access-token), news-shock catalogue + CRUD, the
  full session engine (bots, order books, shocks, warm-up, tick-rate streaming, seeded
  definitions + golden-master determinism tests), session portfolios with live streaming and
  snapshot journal, and **player trading** — order placement into the shared book, order
  log, stop-loss/take-profit ([[Order Placement & Trading]]).
- **Next:** scoring policy + leaderboards ([[Scoring Policy & Leaderboards]], design only),
  per-definition starting cash, route guard / 401-refresh interceptor on the frontend.

---

> [!warning] Everything below is the original 2026-06-24 backend-skeleton status — kept as
> history. Every "in progress" item listed there has since shipped.

| Area      | Decision                                                                                    |
| --------- | ------------------------------------------------------------------------------------------- |
| Backend   | .NET 8 Web API, Clean Architecture (light) + **MediatR** pipeline                           |
| Frontend  | **React + Vite + TypeScript** (SPA) — *not yet scaffolded*                                  |
| Real-time | **SignalR** (Api-layer hubs, consumed via `@microsoft/signalr`)                             |
| Database  | SQL Server via **LocalDB** (`(localdb)\MSSQLLocalDB`, db `MarketSimDb`)                     |
| Auth      | Frontend **JWT** access tokens + **rehydrating refresh tokens**; hydrating API keys planned |
| Time      | **Everything UTC**, front and back — enforced by convention (+ planned EF value converter)  |
|           |                                                                                             |

## Backend layers (dependency rule: inward only)

```
MarketSimApi (Api)  → Infrastructure + Application
Infrastructure      → Application            (holds only MarketSimDbContext + provider)
Application         → Domain                 (handlers, ports, AND impl classes live here)
Domain              → (nothing)
```

Note: this project keeps **service implementations in `Application/Implementations`**
(UserRepository, RefreshTokenService, DateTimeService, JwtTokenIssuer, etc.). Application
references EF Core *core* (for `DbSet`/`IMarketSimDbContext`); the SQL provider stays in
Infrastructure. Deliberate trade — "repositories at the Application surface."

## Done

- [x] 4-project solution skeleton, references wired, builds clean.
- [x] Domain entities: `User`, `Role` (many-to-many), `RefreshToken` (hash stored, sliding `Rehydrate()`).
- [x] `MarketSimDbContext` + `IMarketSimDbContext` abstraction (same scoped instance via DI).
- [x] Migrations: `InitialCreate` (+ seed: Admin/User roles, admin account) and `AddRefreshToken`. Applied to LocalDB.
- [x] Seed admin: `admin` / `Admin123!` (BCrypt) — **change after first login**.
- [x] MediatR pipeline: `ValidationBehavior` (FluentValidation runs before every handler).
- [x] Login slice in correct shape: `LoginInputPort` → `LoginValidator` → `LoginInteractor` → `LoginResponse`; `AuthController` `[AllowAnonymous]` POST `/api/auth/login`.
- [x] Ports defined: `IUserRepository`, `IPasswordHasher`, `IJwtTokenIssuer`, `IRefreshTokenService`, `IDateTime`, `IBase64HashedKeyGenerator`, `IKeyHasher`.
- [x] `UserRepository` implemented (`.Include(Roles).AsNoTracking()`).
- [x] `JwtTokenIssuer` implemented (HS256, claims + expiry via injected `IDateTime`).

## In progress / needs attention

- [ ] **`LoginInteractor.Handle`** — still the stub (`NotImplementedException`); orchestrate the 7 steps.
- [ ] **`RefreshTokenService.IssueAsync`** — uses `DateTime.UtcNow` directly (injected clock unused → CS9113); confirm it returns a *raw* token value, not the stored hash.
- [ ] **`IPasswordHasher`** — no implementation yet (thin BCrypt wrapper) → last unresolved Login port.
- [ ] **JWT roles claim** — currently one comma-joined `"roles"` string; won't satisfy `[Authorize(Roles=...)]`. Switch to one `ClaimTypes.Role` per role.
- [ ] **JWT signing key hardcoded in source** — move to config/secret store before hosting.
- [ ] **`Sub` claim = UserName** — prefer stable `user.ID` for the subject.
- [ ] **UTC EF value converter** — not yet added (no migration needed; normalizes read-back `Kind=Utc`).

## Next steps (suggested order)

1. Implement `IPasswordHasher` (BCrypt) → unblocks `LoginInteractor` resolving all ports.
2. Finish `LoginInteractor.Handle` (lookup → verify → issue JWT + refresh → response).
3. Tidy `RefreshTokenService` (use injected clock; raw-value vs stored-hash).
4. Add UTC value converter to `MarketSimDbContext`.
5. JWT **validation** side: `AddAuthentication().AddJwtBearer(...)` in `Program.cs` (same Issuer/Audience/Key), `UseAuthentication()`.
6. `/auth/refresh` consume slice (hash presented token → lookup → check active → new JWT + rehydrate).
7. Shared auth exception → 401 ProblemDetails mapping in the pipeline.
8. Background **Data Cleanup Service** to reap expired/revoked refresh tokens.

## Later / backlog

- Hydrating API-key auth scheme (second auth scheme → same ClaimsPrincipal).
- SSO: `ExternalLogin` entity (Provider, ProviderKey → User); `PasswordHash` already nullable for it.
- Market data slices, replay SignalR hub, portfolios, paper trading, news/sentiment stretch.
- Scaffold the React + Vite frontend.
