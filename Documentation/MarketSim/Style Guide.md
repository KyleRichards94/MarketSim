---
status: ACTIVE — implemented in frontend/src/styles/theme.css (2026-07-11)
created: 2026-07-11
related: "[[Mockups.canvas|Mockups]]"
---

# MarketLab Style Guide

The visual language from [[Mockups.canvas|Mockups]], implemented as CSS design tokens in
`frontend/src/styles/theme.css` (every token is an `--ml-*` CSS variable; component classes are
`.ml-*`). **Change the token, not the component.**

---

## 1. Palette

| Swatch | Name | Hex | Token | Role |
|---|---|---|---|---|
| 🟦 | Pearl Aqua | `#67CCCA` | `--ml-pearl-aqua` | soft accents, bullish badge borders |
| 🟩 | Dark Cyan | `#139D9B` | `--ml-dark-cyan` | **price up / bullish** (`--ml-up`), live dots |
| 🟢 | Tropical Teal | `#17BEBB` | `--ml-tropical-teal` | **brand / active selection** (`--ml-accent`), logo mark, active pills |
| ⬜ | Frosted Mint | `#D4F4DD` | `--ml-frosted-mint` | chips, highlights (`--ml-accent-soft`) |
| 🟥 | Raspberry | `#D62246` | `--ml-raspberry` | **price down / bearish** (`--ml-down`) AND **primary CTA** (`--ml-cta`) |
| 🟪 | Blackberry Cream | `#4B1D3F` | `--ml-blackberry` | dark accents; reserved for code/console panels (trading-view mockup) |

Neutrals: canvas `#eef2f2` (`--ml-canvas`), surface `#ffffff` (`--ml-surface`), border `#e3e7e7`,
text `#212a2a`, muted `#8a9494`. **Light theme only** — the mockups define no dark mode.

### Semantic rules
- **Teal family = positive/active** (price up, bullish news, selected pill, brand).
- **Raspberry = negative AND call-to-action** (price down, bearish news, "+ Start Session", Buy-side emphasis in the trading mockup is teal / Sell raspberry).
- Charts use the same pair: canvas charts hard-code `#139D9B` up / `#D62246` down (canvas can't read CSS vars cheaply) — if the palette ever changes, update `Sparkline.tsx` + `CandlestickChart.tsx` constants with it.

## 2. Typography

- **Brand & display headings:** handwritten style — `--ml-brand-font: "Segoe Print", "Bradley Hand", "Comic Sans MS", cursive` (system stack, no webfont dependency; mirrors the mockups' hand-drawn "MarketLab" / "Learn — Market metrics").
- **Body/UI:** the app default (system-ui stack from `index.css`).
- **Numbers (prices, quotes, clocks):** monospace `--ml-mono`. Prices are the visual anchor of a card: `1.25rem`, weight 600.

## 3. Shape & depth

- Radius: cards/panels `12px` (`--ml-radius`); pills/buttons/inputs fully rounded (`--ml-radius-pill`).
- Shadow: one soft elevation only (`--ml-shadow`) — mockups are flat-ish, no heavy drop shadows.
- **Dashed borders mean "input or event"**: the session-id input and the news shock badges are dashed; solid borders are structural.
- Placeholder/empty panels use the diagonal hatch (`--ml-hatch`, `.ml-placeholder`) with centred italic label — per the mockups' unpopulated cards/panes.

## 4. Components (class inventory)

| Class | Mockup element |
|---|---|
| `.ml-topbar` `.ml-logo-mark` `.ml-brand` | header: teal "M" square + handwritten MarketLab |
| `.ml-pills` + `.ml-pill(.active)` | segment controls — speed steps (Real-time · 1m · 15m · 1h · 1d), Line/Candles |
| `.ml-btn-cta` | "+ Start Session" (raspberry, pill, white text) |
| `.ml-btn-outline` | Join / Login / secondary actions |
| `.ml-input-dashed` | "Session id..." input |
| `.ml-chip` + `.ml-live-dot` | "Session live" status pill, sim-clock chip |
| `.ml-card` | ticker card (white, radius 12, soft shadow) |
| `.ml-symbol` `.ml-change(.up/.down)` `.ml-price` `.ml-quote-row` | card internals: bold symbol, ▲/▼ %, big mono price, muted bid·ask |
| `.ml-shock-badge(.up/.down)` | dashed news pill: ▲ teal bullish / ▼ raspberry bearish + muted meta line |
| `.ml-section-title` | uppercase sector headers |
| `.ml-hint` `.ml-footer-note` | italic guidance ("click any card → trading view", "… — 12 total") |
| `.ml-placeholder` | hatched empty panes (future: news/order-book, sub-panes) |

## 5. Ticker card anatomy (dashboard mockup)

```
┌────────────────────────────┐
│ NOVA              ▲ 1.2%  │   symbol bold · change % teal/raspberry
│ ~~~~sparkline/candles~~~~ │   chart, teal up / raspberry down
│ 8,817,709                 │   big mono price, thousands separators
│ bid · ask / vol (muted)   │   functional extras, kept quiet
│ ┌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌┐ │
│ ╎ ▲ Major: headline      ╎ │   dashed shock badge
│ └╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌╌┘ │
└────────────────────────────┘
```

## 6. Future surfaces the guide already covers

- **Trading view** (mockup 2): white chart panel, left tool rail of small outline squares, teal `Buy` filled / raspberry `Sell` outline ticket, metrics list with teal "?" chips, hatched placeholders for unbuilt panes, **Blackberry** console strip for the Python strategy editor.
- **Learn modals** (mockup 3): handwritten headings, formula cards on `--ml-canvas` inset panels, teal primary buttons ("Next", "Worked example" chip), quiz option rows as outline pills.

## 7. Do / Don't

- ✅ New UI reads its colors from `--ml-*` tokens; new patterns become `.ml-*` classes in `theme.css`.
- ✅ Green/red instincts → teal/raspberry. No pure `green`/`red`/bootstrap `success`/`danger` colors.
- ❌ No dark backgrounds (the old `bg-dark` shell is retired); Blackberry is an accent, not a surface, except the code console.
- ❌ No new webfonts/CDN assets — the brand font is a local system stack.
