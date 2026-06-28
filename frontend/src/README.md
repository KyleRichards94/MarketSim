# Source structure

A feature-oriented layout that scales without churn. Where a file goes depends on
**how reusable it is**, not what it looks like.

```
src/
├─ app/            App-wide wiring: the router, the layout shell, providers.
│                  Things there's exactly ONE of.
│
├─ pages/          One folder per route. A page composes components + features;
│                  it owns no reusable logic itself.
│                  e.g. HeroPage/, LoginPage/
│
├─ components/     Reusable, presentational UI. Knows nothing about the domain.
│   ├─ ui/         Generic building blocks: Button, Input, Card, Spinner.
│   └─ layout/     Structural pieces: NavBar, Footer, PageContainer.
│
├─ features/       Domain modules — a slice of the app's actual behaviour.
│   └─ auth/       Components + hooks + api calls for ONE feature, grouped together.
│                  (mirrors the backend's vertical slices)
│
├─ lib/            Cross-cutting plumbing, no UI.
│   ├─ api/        The HTTP client + typed endpoint wrappers (talks to /api).
│   └─ utils/      Pure helpers (formatting, guards).
│
├─ hooks/          Reusable custom hooks shared across features.
│
├─ types/          Shared TypeScript types/interfaces.
│
└─ assets/         Images, fonts, static svg.
```

## The one rule that keeps this stable

**Dependencies flow downward, never up.**
`pages → features → components/ui → lib`. A `Button` in `components/ui` must never
import from `features/auth`; an `auth` feature can use a `Button`. This mirrors the
backend's dependency rule and stops the spaghetti that kills React projects.

## Conventions

- **Path alias:** import with `@/...` (e.g. `import { Button } from '@/components/ui/Button'`)
  instead of `../../../`. Configured in `vite.config.ts` + `tsconfig.app.json`.
- **Barrel files:** each component/page folder has an `index.ts` re-exporting its public
  thing, so imports stay clean: `import { LoginPage } from '@/pages/LoginPage'`.
- **One component per folder** once it grows (Component.tsx + its styles + index.ts).
