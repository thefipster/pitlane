# Pitlane — Specification (v1)

Pitlane is a self-hosted web app for tracking what your cars cost. It records every expense — purchase, fuel, insurance, tax, repairs, maintenance, inspections — per car, lets you link related entries together, attach receipts, and see a timeline and statistics for each car.

**Guiding principle: simplicity.** Track the important bits, nothing more. When in doubt, leave it out (see [Non-goals](#non-goals)).

---

## 1. Users & access

- Single user. No accounts, no roles.
- Optional password via environment variable `PITLANE_PASSWORD`.
  - Unset → authentication disabled (assumes protection by network / reverse proxy).
  - Set → login page with a single password field; on success a long-lived session cookie is issued.
- Used from desktop and mobile browsers; the UI must work well on a phone.

## 2. Domain model

### 2.1 Car

| Field | Type | Required | Notes |
|---|---|---|---|
| Id | int | yes | |
| Name | string | **yes** | Display name, e.g. "Golf" |
| Make | string | no | |
| Model | string | no | |
| Year | int | no | |
| LicensePlate | string | no | |
| Vin | string | no | |
| FuelType | enum | no | `Petrol`, `Diesel`, `Electric`, `Hybrid`, `Other` |
| Notes | text | no | |
| SaleDate | date | no | |
| SalePrice | decimal | no | Reduces net cost in statistics |
| IsArchived | bool | yes | Default `false` |

- The initial payment is **not** a car field; it is recorded as a `Purchase` entry, so all money lives in entries.
- **Archiving** hides the car from the default car list; data and statistics stay intact. Archived cars can be shown via a toggle and un-archived.
- **Deleting** a car is a hard delete of the car, all its entries and all attachment files. It requires typing the car's name to confirm.
- The quantity unit for fuel entries derives from `FuelType`: `Electric` → kWh, everything else (incl. `Hybrid`, unset) → litres.

### 2.2 Entry

| Field | Type | Required | Notes |
|---|---|---|---|
| Id | int | yes | |
| CarId | int | yes | |
| Date | date | **yes** | Date only, no time of day |
| Category | enum | **yes** | See below |
| Title | string | no | Short description, e.g. "TÜV main inspection"; max. 200 characters. Empty or whitespace-only is saved as no title. Untitled entries show the category name wherever a title is shown (computed for display, never stored) |
| Amount | decimal | **yes** | `0` allowed; negative allowed (refunds, payouts) |
| Odometer | int (km) | no | |
| Notes | text | no | |
| FollowsEntryId | int | no | Follow-up link, see 2.3 |
| Quantity | decimal | no | **Fuel / Charging only**; litres or kWh |
| IsFullTank | bool | no | **Fuel / Charging only**; default `true` |
| NextDueDate | date | no | **Inspection only**; shown on car overview, no notifications |

**Categories (fixed list):** `Purchase`, `Fuel / Charging`, `Insurance`, `Tax`, `Repair`, `Maintenance`, `Inspection`, `Other`.

**Rules**

- Negative amounts are shown as credits and reduce totals.
- Odometer lower than that of a chronologically earlier entry of the same car → **warning**, saving still allowed.
- Odometer is optional everywhere, but the fuel form encourages it (needed for consumption).
- **Duplicate entry** action: creates a new entry pre-filled from an existing one (date set to today, attachments and follow-up link not copied). This is how recurring costs (insurance, tax) are entered.

### 2.3 Follow-ups (connections between entries)

An entry may optionally point to **one** earlier entry it follows up on, e.g. *TÜV inspection (failed) → Repair → Partial re-inspection*. This is never required or enforced by category.

- Both entries must belong to the **same car**.
- The target may have any date (picking an earlier entry is the norm, but not enforced).
- **No cycles**: an entry cannot (transitively) follow itself.
- An entry can have multiple follow-ups (structure is a tree).
- Deleting an entry **unlinks** its follow-ups (`FollowsEntryId` → null); they are not deleted.
- **Thread view**: from any entry, show the whole tree it belongs to (root and all descendants) with the **total cost** of the thread.

### 2.4 Attachment

| Field | Type | Notes |
|---|---|---|
| Id | int | |
| EntryId | int | |
| OriginalFileName | string | |
| ContentType | string | |
| SizeBytes | long | |
| StoragePath | string | Relative to `/data/attachments/` |
| UploadedAt | datetime | |

- Attachments belong to **entries only** (e.g. purchase contract → on the Purchase entry).
- Multiple attachments per entry.
- Allowed types: PDF, JPEG, PNG, WebP, HEIC. Max **20 MB** per file.
- Images (except HEIC) show thumbnails; PDFs open inline in the browser; HEIC is download-only.
- Files are stored on disk under a generated name (not the original file name); metadata in the database.
- Deleting an entry deletes its attachment files.

## 3. Features

### 3.1 Car list (home)

- All non-archived cars, with a toggle to include archived ones.
- **All-cars overview**: per car its total cost and cost in the current year.
- Create car.

### 3.2 Car page = timeline

The timeline is the car's main page.

- Header: car name and key facts (plate, make/model/year), upcoming `NextDueDate` from the latest inspection entry if set.
- Entries in reverse-chronological order, grouped by year and month.
- Each entry shows: category marker (icon/colour), title, date, amount, odometer, attachment indicator.
- Follow-ups are visually connected (e.g. indented or "↳ follow-up of …").
- Filter by category.
- Actions: add, edit, duplicate, delete entry; open thread view; edit / archive / delete car.
- **Mobile quick entry**: a persistent "Add entry" button on the car page. The new-entry form is pre-filled with today's date, category `Fuel / Charging`, and the last known odometer.

### 3.3 Entry form

- Fields per 2.2; Quantity + Full tank appear only for `Fuel / Charging` (unit label from car fuel type); Next due date only for `Inspection`.
- "Follows" dropdown: searchable list of the same car's entries (date + title + amount).
- Attachment upload (multiple), list with preview/download/remove.
- Odometer warning shown inline (non-blocking).

### 3.4 Statistics (per car)

| Metric | Definition |
|---|---|
| Total cost | Sum of all entry amounts |
| Net cost | Total cost − SalePrice (if set) |
| Cost by category | Sum per category (table + chart) |
| Cost per year / per month | Bar chart over time |
| Running cost per month | Total excluding `Purchase` entries, divided by the number of months the car has been owned (first entry date → SaleDate or today) |
| Cost per km | Net cost ÷ distance driven (max odometer − min odometer); hidden if fewer than two odometer readings |
| Average consumption | L/100 km or kWh/100 km, computed **between full fills only**: for each full fill, sum quantities of all fills since the previous full fill (inclusive of partials) ÷ km since that previous full fill. Requires odometer on the full fills involved. |
| Fuel price trend | Amount ÷ quantity per fuel entry over time (line chart) |

Statistics with insufficient data show a short explanation instead of a value.

### 3.5 Export

- One CSV export covering all cars.
- Semicolon-separated, UTF-8 with BOM, ISO dates (`yyyy-MM-dd`), decimal point.
- Columns: `car; date; category; title; amount; odometer; quantity; full_tank; next_due; follows_entry_id; notes; attachments` (attachment original file names, `|`-separated). Also include `entry_id` as first column so `follows_entry_id` is meaningful. `title` is empty for an untitled entry (no category-name fallback).
- Full backup = copying the `/data` directory.

## 4. Settings & conventions

- **Currency**: single currency from configuration (`PITLANE_CURRENCY`, default `EUR`).
- **Language**: English UI; number/date formatting from configured culture (`PITLANE_CULTURE`, default `de-DE`).
- **Distance**: km only.

## 5. UI & design

The concrete visual design (tokens, typography, page layouts) is in [DESIGN.md](DESIGN.md), with mockups in [`mockups/`](mockups/).

- **Clean, modern, minimalist, dark theme only.** Focus on content and typography rather than chrome: strong type hierarchy, generous spacing, tabular figures for amounts and odometer readings, restrained colour (category colours only as small markers).
- Must not look like a default Material UI app.
- **Layout, navigation, page structure and typography are hand-written HTML/CSS.**
- **MudBlazor is used only for inputs and complex widgets**: form fields, date pickers, selects/autocomplete, dialogs, tables, file upload. Its theme is configured to match the custom dark design.
- **Charts are hand-rolled SVG components** (bar chart, line chart), styled with the same design tokens.
- Responsive; mobile is a first-class target (fuel logging at the pump).

## 6. Architecture

- **.NET 10**, ASP.NET Core, **Blazor with Interactive Server** render mode.
- **SQLite** via **EF Core**; migrations applied automatically on startup.
- One process, server-rendered UI, no separate SPA or public API.

### Solution layout

```
src/
  Pitlane.Application/   class library
  Pitlane.Web/           Blazor web app
tests/
  Pitlane.Tests/         xUnit
```

- **Pitlane.Application** — everything that isn't UI: domain model, application services (cars, entries, follow-up rules, attachments, statistics, CSV export), EF Core `DbContext` + migrations, attachment file storage. Exposes services/interfaces consumed by the web project.
- **Pitlane.Web** — only UI and UI-related logic: Blazor components, layout, CSS, SVG chart components, form models, formatting, auth (login page/cookie). Calls `Pitlane.Application` services; contains no business rules or direct data access.
- **Pitlane.Tests** — tests against `Pitlane.Application`, focused on:
  - consumption between full fills (incl. partial fills, missing odometer),
  - cost per km, net cost, running cost per month,
  - thread totals,
  - follow-up rules (same car, no cycles, unlink on delete).
  - Persistence-related tests use SQLite in-memory. No UI tests in v1.

### Storage

All state lives in one mounted volume:

```
/data/pitlane.db
/data/attachments/...
```

## 7. Deployment & CI

- `Dockerfile` producing a single image.
- Example `docker-compose.yml`: port mapping, `/data` volume, `PITLANE_PASSWORD`, `PITLANE_CURRENCY`, `PITLANE_CULTURE`.
- GitHub Actions: build + test on push/PR. Image publishing (GHCR) is deferred.

## Non-goals

Explicitly out of scope for v1:

- Reminders and notifications (beyond showing an inspection's next-due date)
- Multiple users / accounts
- Multiple currencies, i18n
- Imports (incl. LubeLogger)
- Recurring entries / templates (use *duplicate* instead)
- User-defined categories
- Receipt OCR
- Native mobile app, PWA / offline mode
- Public API
- Light theme
