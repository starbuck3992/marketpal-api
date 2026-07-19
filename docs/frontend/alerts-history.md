# MarketPal API — Alert History / Notification Feed (Frontend Integration Guide)

> Audience: the frontend engineer (and their AI coding agents) building the user's **alert history / notification feed**.
> This document is the **contract** for one new endpoint: `GET /alerts/fires` on `AlertsController`.
> It covers the request, every response property (with nullability), all scenarios, and the surprising bits.
>
> Related: alert **creation/CRUD** (metric + report alerts, delivery-channel selection) is a separate
> surface documented in [`alerts-management.md`](alerts-management.md). This doc is only the **history** of
> alerts that have *fired*.

---

## What the FE needs to do

### Required
- **Build the alert-history feed** against `GET /alerts/fires` (paged, newest-first). It returns the
  caller's fired alerts — one row per time an alert triggered. Render each row from these fields:
  `ticker`, `alertName`, `status`, `triggeredAt`, plus the kind-specific fields below.
- **Handle the two fire shapes** (a row is one or the other — the irrelevant fields are `null`):
  - **Metric fire** (`type = "MetricThreshold"`): show `metricName`, the `observedValue` that crossed,
    the `thresholdValueAtFire`, and `firedForPeriod` (the reporting period, e.g. `"FY-2025"`).
    `eventType` is `null`.
  - **Report fire** (`type = "ReportEvent"`): show `eventType` (`"Earnings"` or `"Insider"`). For
    `Earnings`, `firedForPeriod` holds the **earnings date** (`"2026-02-01"`); for `Insider` it is `null`.
    `metricName`, `observedValue`, `thresholdValueAtFire` are all `null`.
- **Render the `status` badge** — `"Pending"` / `"Sent"` / `"Failed"` — and know it is a **delivery**
  status that changes over time: a fire appears as `Pending` the moment it triggers, then flips to
  `Sent` (or `Failed`) once the delivery job runs. Re-fetch to reflect the change.
- **Paginate** with `page` + `limit`, using `totalCount` to compute the number of pages.

### No action needed
- **Auth** is the standard JWT; results are **already scoped to the caller** — you never pass a user id,
  and you can't see anyone else's fires.
- **`page` / `limit` are clamped server-side** (`page ≥ 1`, `1 ≤ limit ≤ 100`). Out-of-range *numbers*
  are silently clamped, not rejected — you don't need to pre-validate the ranges.
- **The delivered message content** (the estimate-vs-actual numbers, the AI earnings summary, the email
  HTML / Discord embed) is produced entirely server-side at delivery time. It is **not** part of the
  history row and the feed does not need to fetch or compose it.

### Optional
- Localize the **labels** you show for the code fields (`type`, `eventType`, `status`) — the values
  themselves are stable English codes (see [§ Enum reference](#enum--coded-value-reference)) and are
  **never translated** on the wire.
- Poll / refresh the feed (or refetch on focus) so `Pending → Sent` transitions appear without a reload.

---

## Endpoint reference

### `GET /alerts/fires`

The caller's fired-alert history, newest first, paged.

- **Auth:** JWT required (`Authorization: Bearer <token>`). Caller-scoped — returns only the
  authenticated user's fires.
- **Method / path:** `GET /alerts/fires?page=<int>&limit=<int>`

#### Request — query params

| Param | Type | Required | Default | Constraints | Notes |
|---|---|---|---|---|---|
| `page` | int | no | `1` | clamped to `≥ 1` | 1-based page number. Values `< 1` are clamped to `1` (not rejected). |
| `limit` | int | no | `20` | clamped to `1…100` | Page size. `> 100` is clamped to `100`; `< 1` to `1`. |

- Passing a **non-numeric** value (`?limit=abc`) is a model-binding error → **`400`** (ASP.NET default),
  *before* the handler runs. Out-of-range **numbers** are clamped, not 400'd.
- There is no `page=0`; the first page is `page=1`.

#### Response — `200 OK`

```jsonc
{
  "totalCount": 42,          // total fires for this user (across all pages) — use to compute page count
  "items": [
    {
      "id": "8f3b…",                 // this fire's id (Guid)
      "alertId": "1a2c…",            // the alert that produced it (Guid) — links back to the alert
      "alertName": "AAPL revenue > 400B", // the user's own alert name (user-supplied text)
      "ticker": "AAPL",
      "type": "MetricThreshold",     // "MetricThreshold" | "ReportEvent"  (see enum ref)
      "metricName": "Revenue",       // metric fires only; null for report fires
      "eventType": null,             // report fires only ("Earnings"|"Insider"); null for metric fires
      "observedValue": 402000000000, // metric fires only: the value that crossed; null otherwise
      "thresholdValueAtFire": 400000000000, // metric fires only: threshold at fire time; null otherwise
      "firedForPeriod": "FY-2025",   // see the per-type meaning below; may be null
      "status": "Sent",             // "Pending" | "Sent" | "Failed"
      "triggeredAt": "2026-07-14T13:20:05Z" // ISO-8601 UTC, when the alert fired
    }
  ]
}
```

#### Response properties

| Property | Type | Nullable | Meaning |
|---|---|---|---|
| `totalCount` | int | no | Total fires for this user (all pages). `items.length` is at most `limit`. |
| `items[].id` | string (Guid) | no | The fire's id. Unique per firing. |
| `items[].alertId` | string (Guid) | no | The alert definition that produced this fire (for a "view alert" link). |
| `items[].alertName` | string | no | The user-supplied alert name. **User-controlled text** — encode before rendering. |
| `items[].ticker` | string | no | The stock symbol, e.g. `"AAPL"`. |
| `items[].type` | string (code) | no | `"MetricThreshold"` or `"ReportEvent"`. Drives which fields below are populated. |
| `items[].metricName` | string | **yes** | The metric that crossed (e.g. `"Revenue"`, `"NetIncome"`). Non-null **only** for `MetricThreshold`. |
| `items[].eventType` | string (code) | **yes** | `"Earnings"` or `"Insider"`. Non-null **only** for `ReportEvent`. |
| `items[].observedValue` | number | **yes** | The metric value that crossed the threshold. Non-null **only** for `MetricThreshold`. Raw magnitude (revenue can be billions) — format on the FE. |
| `items[].thresholdValueAtFire` | number | **yes** | The user's threshold **as it was when the alert fired**. Non-null **only** for `MetricThreshold`. |
| `items[].firedForPeriod` | string | **yes** | Type-dependent (see below). |
| `items[].status` | string (code) | no | Delivery status: `"Pending"` / `"Sent"` / `"Failed"`. Changes over time. |
| `items[].triggeredAt` | string (ISO-8601 UTC) | no | When the alert fired (not when it was delivered). Sort key — items are returned newest-first. |

**`firedForPeriod` by fire type:**
| Fire | `type` / `eventType` | `firedForPeriod` example | Meaning |
|---|---|---|---|
| Metric | `MetricThreshold` | `"FY-2025"`, `"Q3-2024"` | The reporting period whose value crossed the threshold. |
| Earnings | `ReportEvent` / `Earnings` | `"2026-02-01"` | The **earnings date** (`yyyy-MM-dd`) the actuals landed for. |
| Insider | `ReportEvent` / `Insider` | `null` | Not applicable — insider filings have no period. |

#### Scenarios

| Case | Response |
|---|---|
| Success | `200` `{ totalCount, items[] }` |
| No fires yet (or page past the end) | `200` `{ "totalCount": 0, "items": [] }` (or `totalCount > 0` with an empty `items` when paged past the last page) |
| Missing / invalid JWT | `401 Unauthorized` (no body) |
| Non-numeric `page`/`limit` | `400 Bad Request` (model binding) |

There is no `404` — an authenticated user with no history simply gets an empty list.

---

## Enum / coded-value reference

The FE keys on these **literal string values** (they are the enum names, sent verbatim — never localized,
never renamed without BE coordination):

| Field | Values | Notes |
|---|---|---|
| `type` | `"MetricThreshold"`, `"ReportEvent"` | Selects the fire shape. |
| `eventType` | `"Earnings"`, `"Insider"` | Only present on `ReportEvent` fires. (`13F` is reserved / not yet selectable.) |
| `status` | `"Pending"`, `"Sent"`, `"Failed"` | See the status semantics below. |

**`status` semantics (delivery, not the alert condition):**
- `Pending` — the alert fired and is queued; the delivery job hasn't sent it yet (or is retrying).
- `Sent` — delivered to **at least one** of the user's chosen channels. (A partial success — e.g. email
  sent but Discord DMs closed — still shows `Sent`.)
- `Failed` — every deliverable channel failed, or none was deliverable, after the retry budget.

> `status` says nothing about whether the underlying metric is *still* above the threshold — it only
> reflects notification delivery. A metric fires once per reporting period (rising-edge); it does not
> re-fire while the condition stays true.

---

## ⚠️ Gotchas & surprising behavior — READ THIS

1. **A fire shows up before it's delivered.** New fires are `Pending` immediately; the worker delivers on
   a schedule (every few minutes) and flips them to `Sent`/`Failed`. Don't treat the feed as "delivered
   notifications" — treat it as "alerts that fired, with a delivery status." Refetch to see transitions.
2. **Metric vs report fields are mutually exclusive.** Never assume `observedValue`/`metricName` are
   present — they're `null` on every `ReportEvent` row. Branch on `type`.
3. **`firedForPeriod` is overloaded** — a period label for metric fires, an ISO date for earnings fires,
   `null` for insider. Interpret it based on `type`/`eventType`, not on its own.
4. **`observedValue` / `thresholdValueAtFire` are raw numbers**, potentially very large (revenue in the
   billions) or fractional (ratios). Format them the same way you format the metric elsewhere in the app.
5. **`page`/`limit` clamp instead of erroring.** `?limit=99999` returns 100 items, not a 400. Compute your
   own "next page" from `totalCount` and your requested `limit`.
6. **`alertName` is user-supplied** — HTML-encode it when rendering (it was validated on create but treat
   it as untrusted display text).
7. **No message content here.** The rich delivered payload (EPS beat/miss, AI earnings summary, Discord
   embed) is generated server-side at send time and is **not** exposed on the history row. If you want to
   show an AI earnings summary in-app, that's the separate paid AI-summaries surface — out of scope here.

---

## Suggested FE display rules

- **Row title:** `` `${ticker}` `` + a short line from the fire:
  - Metric → `"{metricName} {observedValue} crossed {thresholdValueAtFire} ({firedForPeriod})"`.
  - Earnings → `"Earnings reported ({firedForPeriod})"`.
  - Insider → `"New insider filing (Form 4/5)"`.
- **Subtitle:** the `alertName` (so the user recognizes which alert they set).
- **Status chip:** `Pending` (neutral/spinner), `Sent` (success), `Failed` (muted error). Optionally hide
  the chip entirely if you'd rather present the feed as pure history.
- **Timestamp:** render `triggeredAt` relative ("2h ago") with the absolute UTC on hover.
- **Empty state:** `totalCount === 0` → "No alerts have fired yet."
