# MarketPal API — Portfolio, Dashboard & AI Summaries (Frontend Integration Guide)

> Audience: the frontend engineer (and their AI coding agents) building the personalized dashboard.
> This document is the **contract** for three controllers: `PortfolioController`, `DashboardController`,
> and `AiSummariesController`, plus the supporting `TokensController` balance endpoint. It describes
> every endpoint, every response property, how data behaves and changes over time, and — importantly —
> the **surprising values** you will see and how to display them.

---

## Table of contents

1. [Mental model](#1-mental-model)
2. [Conventions (auth, casing, dates, errors)](#2-conventions)
3. [Portfolio endpoints](#3-portfolio-endpoints)
4. [Dashboard — source selection (shared by all sections)](#4-dashboard--source-selection)
5. [Dashboard — Earnings](#5-dashboard--earnings)
6. [Dashboard — Insider trades](#6-dashboard--insider-trades)
7. [AI Summaries (earnings + insider)](#7-ai-summaries)
8. [Tokens balance (the 402 companion)](#8-tokens-balance)
9. [Enum / coded-value reference](#9-enum--coded-value-reference)
10. [⚠️ Gotchas & surprising behavior — READ THIS](#10-gotchas--surprising-behavior)
11. [Suggested FE display rules](#11-suggested-fe-display-rules)
12. [User stories & expected flows](#12-user-stories--expected-flows)

---

## 1. Mental model

- The **dashboard is personalized**. Every section is computed over a **source**: the user's
  **portfolio** by default, or one of their **watchlists** when you pass `?watchlistId=<guid>`.
- Current sections: **earnings** and **insider trades**. (Movers, 13F, etc. will follow the same
  shape.) Each section has a **paged list** endpoint and a **highlights** (slim strip) endpoint.
- **AI summaries** are a separate, paid layer. A summary is **generated once across all users**
  (MarketPal pays the AI cost a single time), **cached globally**, and each user **unlocks** it once
  by spending **tokens**. The same user's later views are free. The lists themselves are free.
- The **Portfolio** endpoints just manage which stocks the user owns (tickers only for now).

> For the user-facing flows these endpoints support — and the acceptance criteria each screen should
> meet — see [§12 User stories & expected flows](#12-user-stories--expected-flows).

---

## 2. Conventions

### Auth
- **Every endpoint here requires a JWT** (`Authorization: Bearer <token>`). The user is derived from
  the token — you never pass a user id.
- Missing/invalid token → **`401 Unauthorized`**.

### JSON casing
- Responses are **camelCase** (ASP.NET Core default `System.Text.Json`). So the C# `AddedCount`
  becomes `addedCount`, etc. All property names in this doc are shown as the FE receives them.

### Dates
| Field kind | Type on the wire | Example | Notes |
|---|---|---|---|
| Earnings `date` | date-only string | `"2026-04-15"` | `yyyy-MM-dd`, no time component. |
| Insider `filingDate`, `transactionDate` | ISO-8601 UTC | `"2026-04-15T00:00:00Z"` | Stored at UTC midnight — **treat as date-level**; the time is not meaningful. |
| `resetsAt` (tokens) | ISO-8601 UTC or `null` | `"2026-07-01T00:00:00Z"` | |

### Error model (used across all endpoints)
| Status | Meaning | Body |
|---|---|---|
| `200` | OK | the documented payload |
| `400` | Bad query param (e.g. `page < 0`, `limit` out of range) | error string |
| `401` | No/invalid JWT | (none) |
| `402` | Insufficient tokens (AI endpoints only) | `{ "balance": int, "required": int }` |
| `404` | Resource not found **or** watchlist not owned by caller | (none) |

> **404 is deliberately overloaded for watchlists**: an unowned or non-existent `watchlistId`
> returns `404` (we don't leak whether someone else's watchlist exists). This is different from a
> *valid but empty* source, which returns `200` with an empty list.

---

## 3. Portfolio endpoints

`PortfolioController` — route `/portfolio`. The portfolio is a single implicit set per user
(tickers only; no quantity/cost-basis yet).

### `GET /portfolio`
Returns the user's holdings.

**Response `200`** — `PortfolioHoldingDto[]`:
```json
[
  { "ticker": "AAPL", "companyName": "Apple Inc.", "logoUrl": "https://.../aapl.png" },
  { "ticker": "MSFT", "companyName": "Microsoft Corporation", "logoUrl": null }
]
```
| Property | Type | Notes |
|---|---|---|
| `ticker` | string | Uppercase symbol. |
| `companyName` | string | |
| `logoUrl` | string \| null | May be null — fall back to a placeholder/initials. |

### `POST /portfolio/stocks`
Add tickers to holdings.

**Request body:**
```json
{ "tickers": ["AAPL", "msft", "NVDA"] }
```
**Response `200`:**
```json
{ "addedCount": 2, "notFoundTickers": ["NVDA"] }
```
| Property | Type | Notes |
|---|---|---|
| `addedCount` | int | Number of holdings **newly inserted**. |
| `notFoundTickers` | string[] | Tickers that don't match any known stock (uppercased). |

**Behavior:**
- Tickers are **trimmed, uppercased, de-duplicated**; blank entries ignored.
- Tickers already held are **silently skipped** (not counted in `addedCount`).
- `addedCount` excludes both already-held and not-found tickers. So `addedCount + alreadyHeld +
  notFound.length = distinct submitted`.
- **Idempotent**: re-posting tickers you already own → `addedCount: 0`.
- Empty/blank `tickers` (or `null`) → `{ "addedCount": 0, "notFoundTickers": [] }`.

### `DELETE /portfolio/stocks`
Remove tickers from holdings. Same request body shape as add.

**Response `200`:**
```json
{ "removedCount": 1 }
```
- `removedCount` = rows actually deleted. Removing tickers you don't hold (or unknown tickers) → `0`.

---

## 4. Dashboard — source selection

Every dashboard endpoint accepts the same **source** controls:

| Query param | Type | Default | Behavior |
|---|---|---|---|
| `watchlistId` | Guid (optional) | absent → **portfolio** | When provided, the section is computed over that watchlist's stocks. **Must be owned by the caller** or the endpoint returns `404`. |
| `tickers` | string[] (optional, comma-separated or repeated) | absent → no filter | Narrows the result to the **intersection** of the source and the requested tickers. Tickers not in the source are **silently dropped**. |

Key rules:
- **No `watchlistId`** → portfolio source. Always valid, even if the portfolio is empty.
- **`watchlistId` the user owns** → that watchlist's stocks.
- **`watchlistId` unowned / non-existent** → **`404`** for the whole endpoint.
- **Valid but empty source** (empty portfolio / empty watchlist, or `tickers` filter that matches
  nothing in the source) → **`200`** with an empty list / `totalCount: 0`. Not a 404.

---

## 5. Dashboard — Earnings

`DashboardController` — earnings section.

### `GET /dashboard/earnings`
Paged earnings for the source.

**Query params:** `watchlistId?`, `tickers?`, plus pagination:
| Param | Type | Default | Validation |
|---|---|---|---|
| `page` | int | `0` | **0-based**. `< 0` → `400`. |
| `limit` | int | `20` | `1`–`100`. Outside → `400`. |

**Coverage / ordering:** all past history **plus up to +14 days ahead** (anything further in the
future is excluded). Newest first (`date` desc, then a stable id tiebreaker). Paging walks backward
through history.

**Response `200`** — `DashboardEarningsPageDto`:
```json
{
  "totalCount": 137,
  "items": [
    {
      "id": "0c2f...e6", "stockId": "c7c0...36", "ticker": "AAPL", "companyName": "Apple Inc.",
      "date": "2026-05-01", "announcementTime": "amc", "reported": true,
      "epsActual": 1.65, "epsEstimated": 1.58, "epsSurprisePct": 4.43,
      "revenueActual": 95800000000, "revenueEstimated": 94300000000, "revenueSurprisePct": 1.59,
      "aiSummaryAvailable": true, "aiSummaryUnlocked": false
    }
  ]
}
```
| Property | Type | Notes |
|---|---|---|
| `totalCount` | int | Full match count (after ticker filter, within ≤ today+14d) — use for page count. |
| `items` | `DashboardEarningsDto[]` | The page slice. May be shorter than `limit` on the last page. |

**`DashboardEarningsDto`:**
| Property | Type | Notes |
|---|---|---|
| `id` | Guid | Earnings row id — the handle for `/ai/earnings/{id}/summary`. **⚠️ NOT stable across imports — see [Gotcha #2](#10-gotchas--surprising-behavior). Always use a freshly-fetched id.** |
| `stockId` | Guid | |
| `ticker` | string | |
| `companyName` | string | |
| `date` | date string | `yyyy-MM-dd`. |
| `announcementTime` | string \| null | FMP-provided; commonly `"bmo"` (before market open) or `"amc"` (after market close). May be null/unknown — render no badge then. |
| `reported` | bool | **Derived**: `true` when `epsActual` or `revenueActual` is present (results are in). Upcoming earnings → `false`. |
| `epsActual` | decimal \| null | |
| `epsEstimated` | decimal \| null | |
| `epsSurprisePct` | decimal \| null | `(actual − est)/|est| × 100`, 2dp. **Null** if either is null or est = 0. |
| `revenueActual` | decimal \| null | Absolute dollars (large). |
| `revenueEstimated` | decimal \| null | |
| `revenueSurprisePct` | decimal \| null | Same null rules as EPS. |
| `fiscalYear` | int \| null | Matched 10-Q/10-K report's fiscal year. **Null until the report is filed & imported**, or when no exact match exists. See [§5.5](#55-earnings--report-the-matched-financial-statements). |
| `period` | string \| null | Matched report's fiscal period (`Q1`–`Q4` or `FY`). Send `{ ticker, fiscalYear, period }` to the batch report endpoints (one item = this row's report). |
| `aiSummaryAvailable` | bool | A summary exists globally (someone generated it). |
| `aiSummaryUnlocked` | bool | **This** user has unlocked it (free `GET` available). |

> **`fiscalYear`/`period` → the report.** When both are non-null, the earnings detail page can fetch the
> full quarter's report via the per-type endpoints in [§5.5](#55-earnings--report-the-matched-financial-statements).
> When null, the report isn't available yet (announcements precede the SEC filing by days–weeks) — show
> the earnings numbers without the deep report, and re-check later.

### `GET /dashboard/earnings/highlights`
Slim strip of the **most recent reported** earnings for the source.

**Query params:** `watchlistId?`, `limit?` (default `5`, **silently clamped** to `1`–`50` — no 400).

**Response `200`** — `DashboardEarningsItemDto[]` (plain array, not paged):
```json
[
  { "id": "0c2f...e6", "stockId": "c7c0...36", "ticker": "AAPL", "date": "2026-05-01",
    "epsSurprisePct": 4.43, "revenueSurprisePct": 1.59, "aiSummaryAvailable": true }
]
```
- Content: most recent earnings that have **actuals reported**, `date` desc, up to `limit`. Empty
  array if nothing reported yet.

---

### 5.5 Earnings → report: the matched financial statements

Each reported earnings row exposes `fiscalYear`/`period` (when matched). Use them with the row's
`ticker` to pull the report. There are five **per-type batch** endpoints — each takes a list of
`{ ticker, fiscalYear, period }` cells and returns each one with **YoY growth vs the prior year** and an
optional `properties` filter. A single earnings-detail report is just a **one-item batch**; the same
endpoints serve multi-row and comparison views.

| Method | Path | Body |
|---|---|---|
| POST | `/financials/income-statements?properties=` | `[{ ticker, fiscalYear, period }, …]` |
| POST | `/financials/balance-sheets?properties=` | `[{ ticker, fiscalYear, period }, …]` |
| POST | `/financials/cash-flow-statements?properties=` | `[{ ticker, fiscalYear, period }, …]` |
| POST | `/financials/key-metrics?properties=` | `[{ ticker, fiscalYear, period }, …]` |
| POST | `/financials/ratios?properties=` | `[{ ticker, fiscalYear, period }, …]` |

Example — fetch AAPL's matched income statement (one cell):
```jsonc
// POST /financials/income-statements?properties=revenue,netIncome,epsDiluted
[ { "ticker": "AAPL", "fiscalYear": 2026, "period": "Q2" } ]
// → 200
[ { "ticker": "AAPL", "fiscalYear": 2026, "period": "Q2",
    "data": { "revenue": 95800000000, "revenueYoyGrowth": 4.1, "netIncome": ..., "epsDiluted": ..., /* +metadata */ } } ]
```

- `period` ∈ `Q1` `Q2` `Q3` `Q4` `FY` (the matched value from the earnings row — always a quarter for a
  quarterly announcement).
- **YoY:** every `decimal` field has a sibling `{field}YoyGrowth` (% vs the same period a year earlier),
  computed when the prior-year report exists. `null` when there's no prior-year peer.
- **`properties` (CSV, default = all):** e.g. `?properties=revenue,netIncome` returns only those fields
  on every cell (plus their `…YoyGrowth` and the metadata: `date`, `period`, `fiscalYear`,
  `reportedCurrency`). Use it to trim payloads; omit it to get the whole statement.
- **Response:** `200` with one cell per requested item: `{ ticker, fiscalYear, period, data }`. The key is
  **echoed back for correlation** (cells can have different periods). `data` is **null** when there's no
  report for that cell (unknown ticker, invalid period, or not yet filed/imported) — the batch never
  fails over a single bad cell. `400` only if the body is empty.
- **Matching contract:** the dashboard resolves `fiscalYear`/`period` by matching the announced
  **revenue** to a quarterly income statement **within ~1%**, restricted to a report whose period-end is
  **within ~4 months before the announcement** (so a not-yet-filed quarter can't match the prior one).
  Announced **EPS is only a tiebreaker** — it frequently differs from GAAP `EpsDiluted` (companies report
  adjusted/non-GAAP in the press release), so it doesn't gate the match. The value still won't be exact
  in some cases (restatements, preliminary-vs-final); that's expected. `fiscalYear`/`period` is `null`
  until the 10-Q/10-K is filed and imported — so a freshly-reported earnings row may show numbers with no
  report link yet; re-check after the filing lands.
- **key-metrics / ratios** import from FMP on demand (like their batch siblings); income / balance /
  cash-flow are read-only (bulk-imported elsewhere) and return `404` for that period if not present.

## 6. Dashboard — Insider trades

`DashboardController` — insider section. Source rules from §4 apply.

### `GET /dashboard/insider`
Paged insider transactions for the source.

**Query params:** `watchlistId?`, `tickers?`, `page?` (0-based, default `0`, `<0`→`400`),
`limit?` (default `20`, `1`–`100`, else `400`).

**Coverage / ordering:** **all history** (no date window, unlike earnings), newest filing first
(`filingDate` desc, then stable id tiebreaker).

**Response `200`** — `DashboardInsiderPageDto`: `{ "totalCount": int, "items": DashboardInsiderDto[] }`.

**`DashboardInsiderDto`:**
```json
{
  "id": "202f83d4-...-660", "stockId": "c7c0...36", "ticker": "AAPL", "companyName": "Apple Inc.",
  "filingDate": "2026-04-17T00:00:00Z", "transactionDate": "2026-04-15T00:00:00Z",
  "reportingName": "Borders Ben", "typeOfOwner": "officer: SVP", "transactionType": "M-Exercise",
  "transactionCategory": "OptionExercise", "sentimentDirection": "Neutral",
  "acquisitionOrDisposition": "A", "directOrIndirect": "D", "formType": "4", "formTypeBase": "4",
  "securitiesTransacted": 12000, "securitiesOwned": 250000, "price": 0, "transactionValue": 0,
  "percentageOfHoldings": 5.04, "securityName": "Common Stock", "url": "https://www.sec.gov/...",
  "aiSummaryAvailable": false, "aiSummaryUnlocked": false
}
```
| Property | Type | Notes |
|---|---|---|
| `id` | Guid | Insider trade row id — handle for `/ai/insider/{id}/summary`. (Stable; but still use a fresh id — see §10.) |
| `stockId` | Guid | |
| `ticker` | string | |
| `companyName` | string | |
| `filingDate` | datetime (UTC) | When filed with the SEC. Date-level. |
| `transactionDate` | datetime (UTC) | When the trade occurred. **Drives the AI window + cache key.** Date-level. |
| `reportingName` | string | Insider's name (FMP formatting, often `"Last First"`). |
| `typeOfOwner` | string | Free-text role, e.g. `"officer: CEO"`, `"director"`, `"10% owner"`. |
| `transactionType` | string | Raw FMP value, e.g. `"P-Purchase"`, `"S-Sale"`, `"M-Exercise"`. First char is the SEC code. |
| `transactionCategory` | string (enum) | `OpenMarketBuy` \| `OpenMarketSell` \| `OptionExercise` \| `Award` \| `Gift` \| `Other`. See §9. |
| `sentimentDirection` | string (enum) | `Bullish` \| `Bearish` \| `Neutral`. See §9. |
| `acquisitionOrDisposition` | string | `"A"` (acquired) or `"D"` (disposed). |
| `directOrIndirect` | string | `"D"` (direct holding) or `"I"` (indirect, e.g. via trust). |
| `formType` | string | SEC form, e.g. `"4"`, `"4/A"`. |
| `formTypeBase` | string | Amendment suffix stripped: `"4/A"` → `"4"`. Use for filtering. |
| `securitiesTransacted` | decimal | Shares in this transaction. |
| `securitiesOwned` | decimal | Shares owned **after** the transaction. |
| `price` | decimal | Per-share transaction price. **⚠️ Frequently `0`** for non-open-market lines — see §10 #1. |
| `transactionValue` | decimal | `securitiesTransacted × price`. **⚠️ `0` whenever `price` is `0`.** See §10 #1. |
| `percentageOfHoldings` | decimal \| null | % of the insider's **pre-transaction** position this trade represents. Null when not computable (zero/negative denominator, zero shares). |
| `securityName` | string \| null | e.g. `"Common Stock"`. |
| `url` | string | SEC filing URL — link out. |
| `aiSummaryAvailable` | bool | A summary exists for this stock **on this transactionDate** (shared by all same-day trades — see §10 #3). |
| `aiSummaryUnlocked` | bool | This user unlocked that (shared) summary. |

### `GET /dashboard/insider/highlights`
Slim **conviction strip** — the most significant **open-market** trades.

**Query params:** `watchlistId?`, `limit?` (default `5`, clamped `1`–`50`).

**Response `200`** — `DashboardInsiderItemDto[]`:
```json
[
  { "id": "9f...a1", "stockId": "c7c0...36", "ticker": "AAPL",
    "transactionDate": "2026-03-20T00:00:00Z", "reportingName": "Cook Timothy",
    "transactionCategory": "OpenMarketSell", "sentimentDirection": "Bearish",
    "transactionValue": 41250000, "aiSummaryAvailable": false }
]
```
**Important behavior:**
- Includes **only open-market purchases (`P`) and sales (`S`)** — the real conviction signal — filed
  in the **last 90 days**, ranked by `transactionValue` desc (ties broken by `filingDate` desc).
  Routine compensation (RSU vesting, option exercises, awards, gifts) is **excluded**.
- In practice `transactionValue` here is **> 0**, because open-market `P`/`S` lines always carry a
  real price. Note this is a property of the data, not a query-enforced guard (the server filters on
  transaction *type*, not on `price > 0`) — so keep the `price > 0` display check as a safety net.
- **This strip is frequently empty** for portfolios of mega-caps whose insiders only receive RSUs
  (e.g. AAPL). An empty array is the *honest* signal — render an empty state, not an error. See §10 #4.

---

## 7. AI Summaries

`AiSummariesController` — route `/ai`. One endpoint pair per section.

### Pricing model (how it works and what it costs)
- The dashboard lists are **free**. AI summaries cost **tokens**.
- A summary is **generated once globally** and **cached**. Each user **unlocks** it once (spends
  tokens). The token cost is the **same** whether your request triggers a fresh generation or merely
  unlocks an already-cached summary. The same user's later views are **free**.
- Costs (server-defined): **earnings summary = 15 tokens**, **insider summary = 15 tokens**.

### The flag-driven flow (use the list's `aiSummaryAvailable` / `aiSummaryUnlocked`)
| `aiSummaryUnlocked` | `aiSummaryAvailable` | FE state | Action |
|---|---|---|---|
| `true` | (any) | Unlocked | `GET` the summary (free) and render. |
| `false` | `true` | Available, not yours | Show **"Unlock for 15 tokens"** → `POST` (fast: no AI call). |
| `false` | `false` | Not generated | Show **"Generate summary (15 tokens)"** → `POST` (may take a while: calls the AI). |

### `POST /ai/earnings/{earningsId}/summary`
Unlock or (first time across all users) generate the summary. Charges tokens unless already unlocked.

- **Path:** `earningsId` (Guid) from the earnings list `id`.
- **Responses:**
  | Status | When | Body |
  |---|---|---|
  | `200` | Generated, Unlocked, or AlreadyUnlocked | the content DTO (below) |
  | `402` | Not enough tokens | `{ "balance": int, "required": 15 }` |
  | `404` | Unknown `earningsId` | (none) |

  > All three success outcomes return **`200` + the same content shape** — you cannot (and don't need
  > to) distinguish "generated" vs "unlocked" vs "already unlocked" from the response. Render the
  > content on any `200`.

- **`EarningsSummaryContentDto`:**
  ```json
  {
    "summary": "Apple beat on EPS and revenue...",
    "highlights": ["EPS $1.65 vs $1.58 est (+4.4%)", "Services revenue record"],
    "pros": ["Margin expansion", "Buyback raised"],
    "cons": ["iPhone units flat", "China soft"],
    "outlook": "Bullish"
  }
  ```
  | Property | Type | Notes |
  |---|---|---|
  | `summary` | string | 3–5 sentence narrative. |
  | `highlights` | string[] | |
  | `pros` | string[] | |
  | `cons` | string[] | |
  | `outlook` | string | `"Bullish"` \| `"Bearish"` \| `"Neutral"`. |

### `GET /ai/earnings/{earningsId}/summary`
Free read of a summary **the caller has already unlocked**.
- `200` + `EarningsSummaryContentDto` if unlocked; **`404`** if it doesn't exist or the caller hasn't
  unlocked it. Use this for display when `aiSummaryUnlocked: true`.

### `POST /ai/insider/{insiderTradeId}/summary` and `GET /ai/insider/{insiderTradeId}/summary`
Same mechanics as earnings (`200` / `402 {balance, required}` / `404`; free `GET` only when unlocked).

- **What the insider summary covers:** the stock's insider activity in the **90 days up to (and
  including) this trade's `transactionDate`** — backward only, never future.
- **`InsiderSummaryContentDto`:**
  ```json
  {
    "summary": "Over the prior 90 days, three officers sold a combined $12M...",
    "highlights": ["CEO sold $8M on 2026-03-20", "No open-market buys"],
    "pros": ["..."],
    "cons": ["Cluster of sales into strength"],
    "sentiment": "Bearish"
  }
  ```
  Same shape as earnings except the last field is **`sentiment`** (not `outlook`): `"Bullish"` \|
  `"Bearish"` \| `"Neutral"`.

> **Shared-per-day cache** — critical: the insider summary is keyed on **(stockId, transactionDate)**,
> not the row id. All of a stock's trades on the **same day share one summary**. See §10 #3.

---

## 8. Tokens balance

`TokensController` — the companion to the `402` flow.

### `GET /tokens/balance`
**Response `200`** — `TokenBalanceDto`:
```json
{ "balance": 120, "monthlyAllocation": 200, "resetsAt": "2026-07-01T00:00:00Z" }
```
| Property | Type | Notes |
|---|---|---|
| `balance` | int | Current spendable token balance. |
| `monthlyAllocation` | int | Tokens granted per period for the user's plan; **`0`** if no active plan. |
| `resetsAt` | datetime (UTC) \| null | When the next grant lands. |

Use this to show the balance, and to refresh after a `402` or after a successful unlock.

---

## 9. Enum / coded-value reference

**`transactionCategory`** (insider): `OpenMarketBuy`, `OpenMarketSell`, `OptionExercise`, `Award`,
`Gift`, `Other`.

**`sentimentDirection`** (insider): `Bullish`, `Bearish`, `Neutral`.

These derive from the **first character** of `transactionType` (the SEC Form 4 code):
| Code | Category | Sentiment | Meaning |
|---|---|---|---|
| `P` | `OpenMarketBuy` | `Bullish` | Open-market purchase — real cash, conviction signal. |
| `S` | `OpenMarketSell` | `Bearish` | Open-market sale (noisier: taxes/diversification). |
| `M`,`C`,`X`,`O` | `OptionExercise` | `Neutral` | Option exercise / derivative conversion / **RSU settlement**. Usually `price = 0`. |
| `A`,`F` | `Award` | `Neutral` | Grant/award; tax-withholding. Usually `price = 0`. |
| `G`,`W`,`D` | `Gift` | `Neutral` | Gift / disposition to issuer. Usually `price = 0`. |
| anything else | `Other` | `Neutral` | |

**`acquisitionOrDisposition`**: `"A"` (acquired) | `"D"` (disposed).
**`directOrIndirect`**: `"D"` (direct) | `"I"` (indirect).
**`announcementTime`** (earnings): commonly `"bmo"` (before market open), `"amc"` (after market
close); may be `null`.
**AI `outlook` / `sentiment`**: `"Bullish"` | `"Bearish"` | `"Neutral"`.

---

## 10. Gotchas & surprising behavior

> This is the section to feed your AI agents most carefully.

### 1. Insider `price` / `transactionValue` of `0` is **correct data, not a bug**
Most insider activity is **RSU vesting, option exercises, awards, and gifts** (categories
`OptionExercise` / `Award` / `Gift`). These have **no cash price**, so `price = 0` and therefore
`transactionValue = 0`. This is faithful to the SEC filing — on Form 4, exercise/conversion lines
leave the transaction-price column blank (the option strike lives in a separate column), and RSUs
convert at $0 cost.

**Display rule:** **never show "$0".** For a row with `price === 0` (or category in
`OptionExercise`/`Award`/`Gift`), show a **category badge** (e.g. "RSU/Option exercise", "Award",
"Gift") and the **share count**, not a dollar amount. Only render a dollar value when `price > 0`
(open-market `P`/`S`). The **highlights** endpoint already pre-filters to open-market trades, so its
`transactionValue` is essentially always meaningful — but it filters on transaction *type*, not on
`price > 0`, so keep the `price > 0` guard there too as a safety net.

### 2. Earnings `id` is **not stable** — always use a freshly-fetched id
The earnings import **deletes and re-inserts** rows on each sync, so an earnings `id` you cached
yesterday can be a `404` tomorrow. **Always read the `id` from the current list response immediately
before calling the AI summary endpoint.** Don't persist earnings ids client-side. (The summary itself
survives re-imports because it's cached on `stockId + date`, not on the id. Insider ids *are* stable —
append-only import — but treat both the same way for safety.)

### 3. Insider AI summary is **shared per (stock, transactionDate)**
The cache key is the stock + the transaction **date** (date-only), not the row id. Consequences:
- All of a stock's insider trades **on the same day map to one summary**.
- `aiSummaryAvailable` and `aiSummaryUnlocked` are therefore **identical for all same-day rows**, and
  unlocking via any one of them unlocks the summary for **all** of them.
- **Display rule:** if you render multiple same-day trades for a stock, show **one** unlock control,
  not one per row. After an unlock, flip the flag on every same-day row.

### 4. Highlights strips can be **empty — and that's meaningful**
- **Insider highlights** = open-market `P`/`S` only, last 90 days. A portfolio whose insiders only get
  RSUs (very common: AAPL, MSFT, ...) returns `[]`. Show *"No notable insider buying or selling
  recently"*, not an error or a spinner.
- **Earnings highlights** = most recent *reported* earnings; `[]` if none reported yet.

### 5. `aiSummaryAvailable` vs `aiSummaryUnlocked` mean different things
- `available` = exists globally (someone already paid to generate it). A `POST` will be the **fast**
  unlock path (no AI call).
- `unlocked` = **this** user already paid. A `GET` returns it free.
- `available === false` → a `POST` triggers a **fresh AI generation**, which is slower (see #6).

### 6. `POST` to generate can be **slow**
The first-ever generation for a target calls the AI model and can take **seconds to a couple of
minutes**. Use a loading state and a **generous client-side timeout** on the `POST`. Unlock (cache
hit) and `GET` (read) are fast. (The earnings/insider `GET` summary is always quick.)

### 7. `reported` (earnings) is derived, and surprise % is often `null`
- `reported` is `true` only when an actual EPS or revenue exists. Upcoming/estimate-only rows →
  `reported: false`.
- `epsSurprisePct` / `revenueSurprisePct` are **`null`** when the actual or estimate is missing, or
  when the estimate is `0`. **Render `null` as "—", never "0%".**

### 8. `watchlistId`: `404` (unowned) vs `200` empty (valid but empty)
- Unowned/non-existent `watchlistId` → **`404`** for the whole endpoint (we don't leak existence).
- Owned but empty watchlist, or empty portfolio, or a `tickers` filter matching nothing → **`200`**
  with `items: []` / `totalCount: 0`. Treat these differently in the UI.

### 9. Pagination details
- `page` is **0-based**. List `limit` is `1`–`100` (out of range → `400`). Highlights `limit` is
  **silently clamped** to `1`–`50` (no error).
- `items.length` can be **less than `limit`** on the last page. Use `totalCount` to compute pages.

### 10. `tickers` filter is a silent intersection
Tickers not present in the source are dropped without error. Passing only tickers the user doesn't
hold → an empty page (with `200`).

---

## 11. Suggested FE display rules

A compact cheat-sheet (pseudocode):

```ts
// Insider value cell
const showValue = row.price > 0;
valueCell = showValue ? formatMoney(row.transactionValue) : '—';

// Category → human label
const CATEGORY_LABEL = {
  OpenMarketBuy:  'Buy',
  OpenMarketSell: 'Sell',
  OptionExercise: 'Option / RSU exercise',
  Award:          'Award / grant',
  Gift:           'Gift',
  Other:          'Other',
};

// Sentiment → color
const SENTIMENT_COLOR = { Bullish: 'green', Bearish: 'red', Neutral: 'grey' };

// Surprise %
surpriseCell = row.epsSurprisePct == null ? '—' : `${row.epsSurprisePct}%`;

// AI summary control
if (row.aiSummaryUnlocked)        return <ViewSummary onClick={() => GET(...)} />;     // free
else if (row.aiSummaryAvailable)  return <Unlock label="Unlock · 15 tokens" />;        // POST, fast
else                              return <Generate label="Generate · 15 tokens" />;    // POST, slow

// On 402 from a POST:
//   read body { balance, required }; show "Need {required}, you have {balance}"; refresh /tokens/balance

// Insider same-day grouping: group rows by (stockId, transactionDate); one unlock control per group.
```

Display the AI content as: `summary` paragraph → `highlights` list → `pros`/`cons` two-column lists →
`outlook`/`sentiment` as a colored badge (same palette as `sentimentDirection`).

---

## 12. User stories & expected flows

These describe **what a user is trying to accomplish** and the **acceptance criteria** each screen
must meet, so the FE (and its agents) build the right flows, empty states, and error handling. They
reflect **what is built today** — a tickers-only portfolio, earnings + insider dashboard sections, and
token-gated AI summaries. Anything not listed here (quantity/cost-basis, price P&L, real-time pushes,
notifications, alerts) is **out of scope** for now; don't build UI that implies it exists.

**Persona:** *"investor"* = the authenticated MarketPal user. Every story assumes a valid JWT; a
missing/expired token (`401`) should route to login regardless of the story.

Acceptance criteria use **Given / When / Then** and reference the endpoints and gotchas above.

### Epic A — Manage my portfolio

**A1 — Add stocks I own**
> As an investor, I want to add stocks to my portfolio by ticker, so the dashboard reflects what I own.
- **Given** I enter one or more tickers, **when** I submit, **then** call `POST /portfolio/stocks`
  and show `addedCount` added.
- **Then** any `notFoundTickers` are surfaced inline (e.g. "We couldn't find: NVDA") so I can fix typos.
- **Then** tickers I already hold are a **no-op** (they count toward neither added nor not-found) — do
  **not** show an error; a re-add resulting in `addedCount: 0` is success.
- Input is case-insensitive and de-duplicated client-side is optional (server normalizes anyway).

**A2 — Remove stocks**
> As an investor, I want to remove holdings, so my portfolio stays current.
- **When** I remove tickers, **then** `DELETE /portfolio/stocks`; reflect `removedCount`.
- Removing something I don't hold is harmless (`removedCount: 0`) — no error state.

**A3 — See my holdings**
> As an investor, I want to see my holdings with names and logos, so I recognize them.
- **When** the portfolio screen loads, **then** `GET /portfolio`; render `ticker`, `companyName`,
  and the logo — **fall back to a placeholder/initials when `logoUrl` is null**.
- **Given** I hold nothing, **then** show an **empty state with a CTA to add stocks** (not a spinner/error).

### Epic B — Choose what the dashboard is about

**B1 — Default to my portfolio**
> As an investor, I want the dashboard to default to my holdings, so it's useful with zero setup.
- **When** I open the dashboard, **then** call section endpoints **without** `watchlistId`.

**B2 — Switch to a watchlist**
> As an investor, I want to point the dashboard at one of my watchlists, so I can analyze a themed set.
- **When** I pick a watchlist, **then** pass `?watchlistId=<id>` to the section endpoints.
- **Given** the watchlist isn't mine / doesn't exist (`404`), **then** show "watchlist not found"
  and fall back to the portfolio view.
- **Given** a valid but empty watchlist (`200`, empty), **then** show the section's **empty state**,
  **not** a 404/error. (Empty ≠ not-found — see [§10 #8](#10-gotchas--surprising-behavior).)

**B3 — Filter to specific tickers**
> As an investor, I want to narrow a section to certain tickers, so I can focus.
- **When** I apply a ticker filter, **then** pass `?tickers=AAPL,MSFT`.
- Tickers **not in the current source are silently ignored**; an empty intersection yields an empty
  list (`200`) — show the empty state.

### Epic C — Track earnings for my stocks

**C1 — Browse upcoming & recent earnings**
> As an investor, I want to see earnings for my stocks, newest first, so I know what's coming and what just happened.
- **When** the earnings tab loads, **then** `GET /dashboard/earnings` (paged, 0-based `page`, `limit` 1–100).
- Render `date`, an announcement-time badge (`bmo`/`amc`; **no badge when null**), and a clear
  **reported vs upcoming** state (`reported`).
- Use `totalCount` for pagination; the last page may be shorter than `limit`.

**C2 — See beat/miss vs estimates**
> As an investor, I want to know how a report did versus estimates, so I can gauge performance.
- **Given** a reported row, **then** show EPS & revenue actual/estimate and the surprise %.
- **Given** `epsSurprisePct`/`revenueSurprisePct` is `null` (missing data or estimate = 0), **then**
  render **"—", never "0%"**.
- **Given** an upcoming row (`reported: false`), **then** show estimates only, no surprise.

**C3 — Glance at recent results**
> As an investor, I want a compact strip of my most recent reported earnings, so I get a quick read.
- **When** the dashboard home loads, **then** `GET /dashboard/earnings/highlights?limit=`.
- **Given** nothing has reported yet, **then** show an empty strip (no error).

### Epic D — Track insider activity

**D1 — Browse insider transactions**
> As an investor, I want to see insider trades for my stocks, newest filing first, so I can monitor insiders.
- **When** the insider tab loads, **then** `GET /dashboard/insider` (paged). All history is reachable.
- Render insider `reportingName`, `typeOfOwner`, a **category badge** (`transactionCategory`), a
  **sentiment color** (`sentimentDirection`), `acquisitionOrDisposition`, `formTypeBase`, and shares.
- **Show a dollar `transactionValue` only when `price > 0`; otherwise render "—"** (see D3).

**D2 — See conviction signals**
> As an investor, I want the most significant open-market buys/sells highlighted, so I see real conviction.
- **When** the dashboard home loads, **then** `GET /dashboard/insider/highlights?limit=`.
- This returns **open-market `P`/`S` only, last 90 days, by value** — values are meaningful here.
- **Given** the strip is empty (common for mega-caps whose insiders only get RSUs), **then** show
  *"No notable insider buying or selling recently"* — **this is expected, not an error.**

**D3 — Understand a $0 / option-exercise row**
> As an investor, I don't want to be confused by a $0 insider trade.
- **Given** a row with `price === 0` or category in `OptionExercise`/`Award`/`Gift`, **then** show the
  **category label + share count** (e.g. "Option/RSU exercise · 12,000 sh"), **not "$0"**.
- Offer a tooltip: "Compensation event (RSU/option/award) — no open-market purchase price." (See
  [§10 #1](#10-gotchas--surprising-behavior).)

**D4 — Verify on the SEC filing**
> As an investor, I want to open the original filing, so I can verify.
- Each row links out via `url`.

### Epic E — Get AI insight (token-gated)

**E1 — AI summary of an earnings report**
> As an investor, I want an AI summary of a report, so I understand it without reading the whole release.
- The CTA depends on the row's flags:
  - **Given** `aiSummaryUnlocked: true` → **"View summary"** → `GET /ai/earnings/{id}/summary` (free).
  - **Given** `aiSummaryAvailable: true, unlocked: false` → **"Unlock · 15 tokens"** → `POST` (fast;
    no AI wait).
  - **Given** `aiSummaryAvailable: false` → **"Generate · 15 tokens"** → `POST` (**may take up to a
    couple of minutes** — show a loading state, use a generous timeout).
- **When** any `POST` returns `200`, **then** render `summary` → `highlights` → `pros`/`cons` →
  `outlook` badge, and **flip the row to "unlocked"**.
- **Always pass a freshly-fetched earnings `id`** from the current list (ids churn on import —
  [§10 #2](#10-gotchas--surprising-behavior)).

**E2 — AI summary of recent insider activity**
> As an investor, I want the narrative of a stock's insider activity around a trade, so I grasp the pattern.
- Same flag-driven flow as E1 against `/ai/insider/{id}/summary`; the content's last field is
  **`sentiment`** (not `outlook`).
- **Given** several of a stock's trades share a `transactionDate`, **then** they **share one summary**
  (cache key = stock + date). Show **one** unlock control for the group, and when unlocked, mark **all
  same-day rows** unlocked. (See [§10 #3](#10-gotchas--surprising-behavior).)

**E3 — Handle running out of tokens**
> As an investor, when I can't afford a summary, I want a clear prompt, so I can decide to top up.
- **Given** a `POST` returns `402 { balance, required }`, **then** show "Needs {required} tokens —
  you have {balance}" with a link to upgrade/buy, and **refresh `GET /tokens/balance`**.
- Do **not** consume the token optimistically in the UI until a `200` confirms.

**E4 — Don't pay twice**
> As an investor, I want repeat views of a summary I unlocked to be free.
- **Use `GET` for display** (always free when unlocked); reserve `POST` for the explicit
  unlock/generate action. A `GET` that returns `404` means "not unlocked / doesn't exist" → fall back
  to the unlock/generate CTA.

### Epic F — Understand my token balance

**F1 — See my balance**
> As an investor, I want to see my token balance, allowance, and reset date, so I can budget AI usage.
- **When** the tokens/billing area loads, **then** `GET /tokens/balance`; show `balance`,
  `monthlyAllocation` (**`0` ⇒ "no active plan"**), and `resetsAt` (**null ⇒ "—" / "no scheduled reset"**).

**F2 — Keep the balance accurate**
> As an investor, I want my balance to update after I spend, so the UI never lies.
- **When** an unlock/generate succeeds, or a `402` is returned, **then** re-fetch `GET /tokens/balance`.

### Cross-cutting acceptance criteria (apply to every story)
- **Auth:** any `401` → route to login.
- **Empty vs error:** a `200` with an empty list is an **empty state**; only non-2xx is an error.
  Never show a spinner indefinitely for a legitimately empty result.
- **Loading:** AI `POST` (generate) can be slow; everything else is fast. Disable the action while in
  flight to prevent double-charges.

---

*Generated from the source in `src/MarketPal.Api/Controllers/{Portfolio,Dashboard,AiSummaries,Tokens}Controller.cs`
and the corresponding `Application/{Portfolio,Dashboard,Ai,Tokens}` handlers/DTOs. If an endpoint
changes, update this file alongside the code.*
