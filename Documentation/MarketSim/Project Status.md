# MarketLab — Project Status

> Living status note. Last updated: **2026-06-24**
> Related: [[Architecture - Skeleton Core.canvas]]

## Snapshot

Full-stack financial analytics & replay platform (historical market replay, portfolio
analytics, paper trading; news/sentiment as a stretch goal). Local-first, built to host
globally later.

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
