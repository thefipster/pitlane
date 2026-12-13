# Pitlane — Design (v1)

This document fixes the visual design for the v1 UI described in [SPEC.md §5](SPEC.md#5-ui--design). The reference mockup is **[`mockups/d-tachograph-board.html`](mockups/d-tachograph-board.html)** ("Tachograph board"). When this document and the mockup disagree, this document wins.

## How we got here

Three directions were explored first. All four mockups live in [`docs/mockups/`](mockups/) and share one set of sample data ([`data.js`](mockups/data.js)): a Golf with a failed inspection → brake repair → re-inspection thread, an electric Zoe, and an archived Fiesta.

| Mockup | Idea | Outcome |
|---|---|---|
| [A. Service book](mockups/a-service-book.html) | Petrol-ink service booklet, licence plates as car identity, round inspection sticker | Not chosen |
| [B. Tachograph](mockups/b-tachograph.html) | Graphite/violet, side rail, spine timeline with thread trace, radial year disc, pump-first form, wide Archivo type | **Layout and palette chosen** |
| [C. Pit board](mockups/c-pit-board.html) | Slatted pit-wall boards, Big Shoulders Display numerals, phone-first | **Typography chosen** |
| [D. Tachograph board](mockups/d-tachograph-board.html) | B's design set in C's type | **Chosen direction** |

Open [`mockups/index.html`](mockups/index.html) to compare them. The pages load `data.js` by relative path, so serve the folder (for example `python -m http.server` in `docs/mockups/`) instead of opening the files directly from disk.

## Principles

1. **Numbers are the content.** Amounts, odometer readings and totals are set in the display face and are the largest thing in their row. Everything else steps back.
2. **One accent, used for meaning.** Violet (`--trace`) marks the primary action, the current period, focus, and follow-up threads. It never decorates.
3. **Category colour is a marker, not a fill.** It appears as a dot, ring or thin bar beside an entry, never as a background.
4. **Phone first for logging.** Adding a fuel entry at the pump must work with one thumb: a persistent "Add entry" button, big number fields, a sticky save bar.

## Colour

Dark theme only. All values are CSS custom properties on `:root`.

| Token | Value | Use |
|---|---|---|
| `--bg` | `#1C1B22` | Page background |
| `--side` | `#17161C` | Side rail, segmented-control track |
| `--panel` | `#23222B` | Input fields, chart tracks |
| `--raise` | `#2C2A35` | Selected nav item, active tab, the watermark year |
| `--rule` | `#34323E` | Dividers, borders, the timeline spine |
| `--text` | `#ECE9F1` | Primary text |
| `--muted` | `#9C98A9` | Secondary text, labels |
| `--faint` | `#666274` | Tertiary text, inactive bars |
| `--trace` | `#B8A8F5` | Accent: primary button, focus ring, current month/year, thread trace |

**Category markers**

| Category | Token | Value |
|---|---|---|
| Purchase | `--c-purchase` | `#D8C690` |
| Fuel / Charging | `--c-fuel` | `#7DB6E0` |
| Insurance | `--c-insurance` | `#D79BC8` |
| Tax | `--c-tax` | `#E0A080` |
| Repair | `--c-repair` | `#EE7B7B` |
| Maintenance | `--c-maintenance` | `#8CCB9B` |
| Inspection | `--c-inspection` | `#EDD56A` |
| Other | `--c-other` | `#9C98A9` |

- Negative amounts (credits, refunds) use `--c-maintenance` green.
- The odometer warning uses `--c-inspection` yellow.
- Insurance was moved off the accent violet so a thread trace can't be mistaken for an insurance entry.

## Typography

Two families from Google Fonts:

| Role | Family | Weights | Notes |
|---|---|---|---|
| Display (`--board`) | **Big Shoulders Display** | 700–900 | Car names, page and month headings (uppercase), all amounts, KPI figures, the number fields in the entry form, the watermark year |
| Text | **Atkinson Hyperlegible Next** | 400, 500, 700 | Everything else: entry titles, labels, notes, buttons, nav, chart axes |

- `font-variant-numeric: tabular-nums` on `body`, so columns of amounts and odometer readings line up.
- Display text in uppercase is a deliberate pit-board reference and only applies to the display face. Labels stay in sentence case.
- Big Shoulders is condensed, so it is set larger than a normal face would be:

| Element | Desktop | Phone |
|---|---|---|
| Car name on car page | 80px | 60px |
| Page heading | 54px | 44px |
| Car name on home | 60px | 50px |
| Watermark year in timeline | 120px | 84px |
| Headline KPI (total cost) | 58px | 46px |
| Other KPIs | 40px | 30px |
| Entry-form number fields | 54px | 44px |
| Timeline amount | 28px | 24px |
| Month heading | 24px | 24px |
| Body text | 16px | 16px |
| Secondary text | 14–15px | 14px |

Nothing smaller than 12px (chart axis labels only).

## Layout

### Shell

```
desktop (≥ 720px content width)          phone
┌────────┬──────────────────────────┐    ┌──────────────────┐
│PITLANE │                          │    │ PITLANE     Golf │  top bar
│ Golf ◀ │  page content            │    ├──────────────────┤
│ Zoe    │  (max ~1080px, left-     │    │ page content     │
│ Add car│   aligned, 40px gutter)  │    │                  │
│ ────── │                          │    │       [Add entry]│  sticky button
│All cars│                          │    └──────────────────┘
│Export  │                          │
└────────┴──────────────────────────┘
```

- **Side rail** (220px, `--side`): app name, one link per non-archived car with its plate, Add car, then All cars and Export CSV. On a phone it collapses into a top bar showing the current car.
- Content is left-aligned. Sections are separated by `--rule` lines and spacing, not cards.

### Home: all cars

- Heading "All cars" and a one-sentence summary of this year's spend across cars.
- One row per car: name (display face), make/model/year/plate, then 2026 / Total / Odometer figures; on the right, a 12-bar strip of this year's spend per month, with the current month in `--trace`.
- Archived cars render at 50% opacity with "Sold <date> for <price>" instead of the strip. A toggle shows or hides them.

### Car page: header and tabs

- Car name, facts line (plate, make/model, year, odometer in bold).
- "Inspection due" badge: a ring in `--c-inspection` holding the month number, with the month and year beside it. Shown only when the latest inspection has a `NextDueDate`.
- Segmented tabs: Timeline / Statistics / Details.

### Timeline

```
 2026                                         ← watermark year (--raise)
 DECEMBER  74,21 €                            ← month heading + month total
   08  ○  Full tank                 74,21 €
       │  87.412 km, 41,46 L    Fuel / Charging
 SEPTEMBER 649,32 €
   26  ○  Partial re-inspection     27,90 €  ●
       │  follow-up of …                      │  ← thread trace (--trace)
   24  ○  Full tank                 70,12 €   │
   19  ○  Front brake discs …      412,80 €  ●
   12  ○  Main inspection, failed  138,50 €  ●
          Thread of 3 entries, 579,20 € in total
```

- Grid: day | spine | body. The spine node is a ring in the category colour.
- Body: title (with an attachment count; an untitled entry shows its category name), secondary line (odometer, quantity/partial, "follow-up of …"), amount right-aligned in the display face, category name under it (hidden on phone).
- **Follow-up threads**: rows in a thread get a faint violet tint, and a vertical violet line with dots links them in the right gutter. The root row carries "Thread of N entries, <total> in total" and opens the thread view.
- Filter by category through a "Show: All categories" control.

### Statistics

- Top: the **year disc** on the left (SVG, 12 sectors, radius = month spend, current month in `--text`, highest month in `--trace`, year and year total in the centre). On the right, the KPI list: total cost (large, with a note on net cost), running cost per month, cost per km, average consumption, last fuel price.
- Below, three panels: running costs by category (bars, purchase excluded so the rest stays readable, with the purchase amount in the note), cost per year (bar chart, current year in `--trace`, purchase year broken so it doesn't flatten the rest), fuel price per litre (line chart with a light area fill).
- When there isn't enough data, a statistic shows a short sentence saying why instead of a value (SPEC §3.4).

### Entry form

- Opened from "Add entry"; pre-filled per SPEC §3.2 (today, Fuel / Charging, last odometer).
- **Pump block first**: Amount and Quantity as two big display-face fields side by side, with the unit (€, L or kWh from the car's fuel type) beside each.
- A derived line under it ("That's 1,80 € per litre, 0,01 € more than last time.") as an instant check for typos.
- Category as a row of pills; the selected one is inverted (text colour background).
- Then Date and Odometer, Full tank switch, Title, Follows (searchable), Notes, Receipts (thumbnails plus an add tile).
- Title is optional (no required marker); its placeholder is the selected category name and follows category changes.
- **Odometer warning** inline under the field in yellow, non-blocking: "87.142 km is lower than the 87.412 km logged on 08.12.2026. Check for a typo; you can still save."
- Phone: the Cancel / Save entry bar sticks to the bottom.

## Components and MudBlazor

Per SPEC §5, layout, navigation and typography are hand-written; MudBlazor supplies inputs and complex widgets only.

| Piece | Built with |
|---|---|
| Side rail, top bar, tabs, headings, timeline, home rows, KPI list | Hand-written HTML/CSS |
| Year disc, bar charts, line chart, month strips | Hand-rolled SVG / HTML bars using the tokens above |
| Text, number and date fields, switch, autocomplete (Follows), file upload, dialogs (delete car) | MudBlazor, themed: background `--panel`, line `--rule`, primary `--trace`, text `--text`/`--muted`, fonts from this doc |
| Pump fields | MudBlazor numeric fields with the display face applied via CSS |

Buttons are pill-shaped (`border-radius: 999px`): primary is `--trace` on `--bg` text, secondary is a `--rule` outline.

## Accessibility and quality floor

- Focus: 2px `--trace` outline with a 2px offset on every interactive element.
- Touch targets at least 44px; inputs at least 16px text, so iOS doesn't zoom.
- Contrast: `--text` and `--muted` on `--bg` meet WCAG AA for body text; `--faint` is only for non-essential text.
- Charts have an `aria-label` summarising the finding, and each bar or sector has a `<title>`.
- No ambient motion. Anything added later respects `prefers-reduced-motion`.

## Formatting

Follows SPEC §4: currency from `PITLANE_CURRENCY`, numbers and dates from `PITLANE_CULTURE` (mockups use `de-DE`: `1.234,56 €`, `13.12.2026`), distances in km. Month names are in English to match the UI language.
