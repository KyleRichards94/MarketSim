---
status: FUTURE GUIDE — not executed yet
created: 2026-07-19
related:
  - Project Status
  - Core Simulation
---

# Deploying to Railway (with Hostinger DNS)

> Future runbook for a **quick & dirty live** MarketLab. Domain stays at Hostinger
> (`developkr.tech`); compute runs on [Railway](https://railway.app). This is not a production
> hardening checklist — it is the shortest path to a public URL + custom domain.
>
> Related: [[Project Status]] · local proxy notes in `frontend/vite.config.ts`

## Why this shape

| Piece                    | Where                            | Why                                                   |
| ------------------------ | -------------------------------- | ----------------------------------------------------- |
| Domain / DNS             | **Hostinger** (`developkr.tech`) | Already owned; no second domain purchase              |
| App hosting              | **Railway**                      | Runs containers; fine for .NET 8 + SignalR WebSockets |
| Shared Hostinger hosting | **Not used**                     | PHP shared hosting cannot run ASP.NET Core / SignalR  |

Railway gives a free `*.up.railway.app` hostname immediately. Custom domain is optional and
points Hostinger DNS at Railway (CNAME + TXT). You do **not** buy a domain from Railway.

## What we are deploying

MarketLab is two processes today:

1. **API** — `backend/MarketSimApi` (.NET 8, SQL Server, SignalR hub at `/hubs/session`)
2. **SPA** — `frontend` (Vite/React; locally proxies `/marketSimApi` → `/api` and `/hubs` → API)

Locally the browser is same-origin via the Vite proxy. Live, pick **one** of these topologies:

| Topology | Pros | Cons |
| -------- | ---- | ---- |
| **A. Two Railway services** — `api.…` + `www.…` | Clear split; matches current projects | Needs CORS + SPA env for API/hub base URLs |
| **B. One service** — API serves published SPA static files | Same-origin; SignalR stays `/hubs/session` | Small Program.cs + publish step change |

**Recommendation for first live:** Topology **B** if you want the least frontend churn; Topology
**A** if you want to keep API and SPA deploys independent. Either works with `developkr.tech`.

## Prerequisites (before you click Deploy)

Work items that do **not** exist yet — do these when you actually ship:

1. **SQL Server on Railway (or managed SQL)** — local `(localdb)` will not travel. Options:
   - Railway SQL Server / Postgres plugin (if you stay on SQL Server, prefer a SQL Server
     addon or an external Azure SQL / managed instance), **or**
   - Point `ConnectionStrings__Default` at a cloud SQL Server you already have.
2. **Production secrets** (Railway Variables, never commit):
   - `ConnectionStrings__Default`
   - `Jwt__SigningKey` (long random; required — see `Program.cs` `ValidateOnStart`)
   - `Jwt__Issuer` / `Jwt__Audience` (match what the SPA expects)
   - `ImageStore__Root` (or a volume path Railway persists for backplates)
3. **SPA → API base URL** (Topology A only) — today `UriBuilder` hardcodes `/marketSimApi/…`
   and the hub uses `/hubs/session`. For a split origin you need a build-time base (e.g.
   `VITE_API_BASE`) and CORS on the API. Topology B avoids that.
4. **Dockerfile(s)** or Railway Nixpacks config — repo has none yet; add when ready.
5. **EF migrations on deploy** — run `dotnet ef database update` in a release step or
   startup (see [[Migration Script]] for the local commands).

## Railway account / plan (rough)

- Trial / Hobby is enough for a demo session or two.
- Expect cost from **always-on API** + **SQL** + RAM (sim + SignalR is not a tiny static site).
- Custom domains are a Railway feature; not a separate SKU — you bring `developkr.tech`.

## Step-by-step (when ready)

### 1. Create a Railway project

1. New project → deploy from GitHub (`MarketSim` repo) or CLI.
2. Add **API** service from `backend/MarketSimApi` (Dockerfile or Nixpacks detecting .NET).
3. Add database (SQL Server preferred for current EF provider) and wire the connection string.
4. Set Variables listed above. Redeploy until `/api/health` (or your health route) returns OK
   on the Railway-provided URL.

### 2. Deploy the SPA

**Topology A — second service**

1. Build: `npm ci && npm run build` in `frontend` (set `VITE_*` if needed).
2. Serve `frontend/dist` (nginx/Caddy static image or Railway static template).
3. Configure API CORS for the SPA origin.
4. Point hub URL at `https://api.…/hubs/session`.

**Topology B — API serves SPA**

1. Publish SPA into something the API can `UseStaticFiles` / `MapFallbackToFile("index.html")`.
2. Keep browser calls as `/marketSimApi`… **or** change SPA to `/api` and drop the rewrite —
   decide once and document in this note when you do it.
3. Single Railway public URL for both HTTP and WebSockets.

### 3. Smoke-test on `*.up.railway.app`

Before touching DNS:

- [ ] Health / login / refresh
- [ ] Start or join a session; SignalR connects (WebSocket, not long-poll only)
- [ ] Place an order; portfolio updates arrive
- [ ] Admin game-type list + backplate image load
- [ ] Warm-up + tick stream under a published definition

### 4. Attach `developkr.tech` (Hostinger DNS)

Domain stays registered/DNS-hosted at Hostinger. Railway only needs records.

1. In Railway service **Settings → Public Networking → Custom Domain**, add e.g.:
   - `app.developkr.tech` (recommended first), or
   - `www.developkr.tech`, or
   - apex `developkr.tech` (harder — needs ALIAS / CNAME flattening).
2. Railway shows **two** records — add **both** in Hostinger DNS exactly:
   - **CNAME** (or ALIAS at apex) → the Railway target (`….up.railway.app`)
   - **TXT** ownership verify (`_railway-verify.…` / value Railway shows)
3. Wait for Railway to mark the domain verified and issue SSL.
4. Missing TXT → custom domain often **404** even if CNAME resolves. Both are required.
5. DNS TTL: can take minutes to hours; rarely longer.

**Apex tip:** If Hostinger cannot flatten CNAME at `@`, use `app.` or `www.` and HTTP-redirect
the root later. Do not invent a static A record to Railway — they do not publish a stable IP
for this purpose.

### 5. Split hostnames (optional)

| Hostname | Service |
| -------- | ------- |
| `app.developkr.tech` | SPA (or combined Topology B) |
| `api.developkr.tech` | API only (Topology A) |

Add a custom domain on **each** Railway service and matching CNAME+TXT pairs. Prefer one
hostname for v1.

## SignalR / WebSockets notes

- Hub path today: `/hubs/session` (JWT via `?access_token=` — already implemented).
- Railway supports WebSockets on public HTTPS domains; if the client falls back to SSE/long
  poll only, check that nothing in front is stripping `Upgrade` headers (unusual on Railway
  itself).
- Same-origin (Topology B) avoids CORS preflight pain for hubs.

## What Hostinger is *not* doing

- Not running `dotnet`.
- Not reverse-proxying to your laptop.
- Not storing the SQL database (unless you separately buy Hostinger VPS/SQL — out of scope
  here).

Hostinger = **registrar + DNS panel**. Railway = **runtime**.

## Out of scope for this guide (do later)

- Multi-region / HA for `SessionHost` (in-memory running markets are **single instance** —
  scaling replicas without sticky affinity will split sessions)
- Blob storage for backplates instead of disk volume
- CI/CD (GitHub Actions → Railway)
- Staging vs production project split
- Observability, rate limits, WAF

`SessionHost` is a process singleton ([[Project Status]]). For a demo, **one API replica** is
correct. Horizontal scale needs a different session-host story.

## Checklist — "we are live"

- [ ] Railway project + SQL + secrets
- [ ] API healthy on `*.up.railway.app`
- [ ] SPA reachable; auth works
- [ ] SignalR join + trade smoke test
- [ ] Custom domain CNAME **and** TXT on Hostinger
- [ ] HTTPS green on `app.developkr.tech` (or chosen host)
- [ ] Migrations applied; seed admin still usable
- [ ] Note the live URL + topology (A/B) back into [[Project Status]]

## References

- Railway domains: https://docs.railway.com/networking/domains/working-with-domains  
- Local API/hub proxy: `frontend/vite.config.ts`  
- JWT + hub token: `backend/MarketSimApi/MarketSimApi/Program.cs`  
- Migrations: [[Migration Script]]
