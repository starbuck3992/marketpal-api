# Alerts — management API (FE integration)

A brand-new user-facing feature: users define **alerts** on a stock — either a **metric threshold** (a fundamental metric crossing a value) or a **report event** (new earnings actuals / insider filing) — and pick how they'd be notified (email / Discord). This card ships the **definition + management API only**.

## What the FE needs to do

**Required — build the alerts UI against the new `/alerts` API:**
- **List** the user's alerts — `GET /alerts` (both kinds in one list; branch on `type`).
- **Create**, two forms:
  - Metric-threshold — `POST /alerts/metric` (stock + metric + operator + value + frequency).
  - Report-event — `POST /alerts/report` (stock + event type).
- **Edit** — `PATCH /alerts/{id}` (name / enabled / delivery channels only).
- **Delete** — `DELETE /alerts/{id}`.
- **Populate the metric picker from `GET /alerts/metrics`** — the server-owned allow-list, grouped by source. Send back the **exact metric-name token** the catalog gives you (e.g. `"Revenue"`), not a display label.
- **Key on the literal code-field strings** (`type`, `operator`, `frequency`, `eventType`, and the delivery-channel tokens) and map them to display labels yourself — the API returns English enum names.
- **Surface `400` and `409` bodies** — both are a plain message string. `409` = duplicate name, duplicate rule, or the 100-alerts-per-user cap; `400` = validation.

**No action needed / be aware:**
- **Alerts don't fire or notify yet.** This card only *stores* definitions. Choosing Email/Discord saves a preference — **no email/DM is sent (later card), and nothing triggers (later card).** Gate the UI copy accordingly ("you'll be notified once alerting goes live") so users aren't misled.
- All endpoints are **new/additive** — nothing existing changed.

**Optional:**
- Localize the code-field **display labels** (operator/frequency/event-type) for `cs` users — the API intentionally returns English enum names as stable keys.

---

## Endpoints (all JWT; a caller only ever sees/affects their own alerts)

| Method | Path | Purpose | Success | Errors |
|---|---|---|---|---|
| `GET` | `/alerts` | List caller's alerts | `200` `AlertDto[]` (`[]` if none) | `401` |
| `GET` | `/alerts/metrics` | Alertable-metric catalog | `200` `AlertMetricGroup[]` | `401` |
| `GET` | `/alerts/{id}` | One alert | `200` `AlertDto` | `401` · `404` |
| `POST` | `/alerts/metric` | Create metric-threshold alert | `201` `{ id }` | `400` · `401` · `409` |
| `POST` | `/alerts/report` | Create report-event alert | `201` `{ id }` | `400` · `401` · `409` |
| `PATCH` | `/alerts/{id}` | Update name / enabled / channels | `200` `AlertDto` | `400` · `401` · `404` · `409` |
| `DELETE` | `/alerts/{id}` | Delete alert | `204` | `401` · `404` |

`{id}` is a GUID. A non-owner (or unknown id) always gets **`404`**, never `403` — existence isn't leaked.

---

## Code-field reference (exact literal values — key on these)

| Field | Values |
|---|---|
| `type` (alert kind) | `"MetricThreshold"` · `"ReportEvent"` |
| `operator` (metric alerts) | `"GreaterThan"` · `"LessThan"` · `"GreaterThanOrEqual"` · `"LessThanOrEqual"` · `"EqualTo"` |
| `frequency` (metric alerts) | `"Annual"` · `"Quarterly"` |
| `eventType` (report alerts) | `"Earnings"` · `"Insider"` |
| delivery channel tokens | `"Email"` · `"Discord"` |

On **input**, these are parsed case-insensitively (`"annual"` works). On **output**, they come back in the canonical casing above. `13F` report alerts are **not** offered yet (reserved).

---

## `AlertDto` (response shape for list / detail / update)

```jsonc
{
  "id": "3f...e1",              // GUID
  "type": "MetricThreshold",   // "MetricThreshold" | "ReportEvent"
  "ticker": "AAPL",            // string
  "name": "AAPL revenue > 400B",// string, the user's label
  "isEnabled": true,           // bool
  "deliveryChannels": ["Email","Discord"], // string[], subset of Email/Discord, always ≥1

  // Metric-threshold fields — populated when type == "MetricThreshold", else null:
  "metricName": "Revenue",     // string | null (a catalog token)
  "operator": "GreaterThan",   // string | null (see code-field table)
  "thresholdValue": 400000000000, // number | null (decimal)
  "frequency": "Annual",       // string | null ("Annual" | "Quarterly")

  // Report-event field — populated when type == "ReportEvent", else null:
  "eventType": "Earnings",     // string | null ("Earnings" | "Insider")

  "createdAt": "2026-07-04T15:40:52Z" // datetime
}
```

**Discriminator rule:** when `type == "MetricThreshold"`, the four metric fields are set and `eventType` is `null`; when `type == "ReportEvent"`, `eventType` is set and the four metric fields are `null`.

---

## `GET /alerts/metrics` — the metric catalog

Returns `AlertMetricGroup[]` — the only metric names accepted by `POST /alerts/metric`, grouped by their financial source:

```jsonc
[
  { "source": "IncomeStatement",  "metrics": ["Revenue", "GrossProfit", "NetIncome", "Eps", ...] },
  { "source": "BalanceSheet",     "metrics": [...] },
  { "source": "CashFlowStatement","metrics": [...] },
  { "source": "KeyMetrics",       "metrics": ["MarketCap", "CurrentRatio", "ReturnOnEquity", ...] },
  { "source": "Ratios",           "metrics": ["CurrentRatio", "DebtToEquityRatio", "DividendYield", ...] }
]
```

- Values are the **period-based fundamentals** (income statement / balance sheet / cash flow / key metrics / ratios). **No** TTM metrics, **no** live price/quote fields.
- A metric name can appear under **more than one source** (e.g. `CurrentRatio` is in both `KeyMetrics` and `Ratios`) — that's expected; it's still one valid token.
- The list is static per deploy (safe to cache client-side).

---

## Requests

### `POST /alerts/metric` → `CreateMetricAlertRequest`
| Field | Type | Required | Notes |
|---|---|---|---|
| `ticker` | string | yes | Must be a known stock (case-insensitive). |
| `metricName` | string | yes | Must be a catalog token from `GET /alerts/metrics` (case-insensitive). |
| `operator` | string | yes | One of the operator values above. |
| `thresholdValue` | number | yes | Decimal; large or fractional both fine. |
| `frequency` | string | yes | `"Annual"` or `"Quarterly"`. |
| `deliveryChannels` | string[] | yes | ≥1 and ≤2 items from `Email`/`Discord`; case-insensitive; dupes collapsed. |
| `name` | string | yes | 1–100 chars; unique among the caller's alerts. |

### `POST /alerts/report` → `CreateReportAlertRequest`
| Field | Type | Required | Notes |
|---|---|---|---|
| `ticker` | string | yes | Known stock. |
| `eventType` | string | yes | `"Earnings"` or `"Insider"`. |
| `deliveryChannels` | string[] | yes | As above. |
| `name` | string | yes | 1–100 chars, unique per user. |

### `PATCH /alerts/{id}` → `UpdateAlertRequest` (partial — send only what changes)
| Field | Type | Notes |
|---|---|---|
| `name` | string \| omitted | 1–100 chars, unique per user. |
| `isEnabled` | bool \| omitted | Pause/resume without deleting. |
| `deliveryChannels` | string[] \| omitted | If sent, must be a valid non-empty ≤2 set. |

**The rule itself is immutable** — you cannot PATCH the stock, metric, operator, threshold, frequency, or event type. To change those, **delete and recreate**.

Both create endpoints return `201` with `{ "id": "<guid>" }`.

---

## Scenarios & error bodies

- **Create OK** → `201` `{ "id": "<guid>" }`.
- **Validation** → `400`, body is a **plain message string** (e.g. `"Operator must be one of: ..."`, `"Unknown ticker 'XYZ'."`, `"Unknown metric '...'. See GET /alerts/metrics ..."`, `"Select at least one delivery channel (Email, Discord)."`, `"Too many delivery channels."`, `"Name is required and must be 1-100 characters."`).
- **Conflict** → `409`, plain message string. Three causes, all 409:
  - duplicate **name** — `"You already have an alert with this name."`
  - duplicate **rule** — `"You already have this metric alert."` / `"... report alert."`
  - **cap reached** — `"You have reached the maximum of 100 alerts."`
- **List empty** → `200` `[]`.
- **Get / Patch / Delete on someone else's or missing id** → `404` (no body).
- **Update OK** → `200` with the full updated `AlertDto`.
- **Delete OK** → `204` (no body).
- **No/expired JWT** → `401`.

> Error bodies are the raw message (not a `{ code, message }` object). Surface the string; don't parse a structure out of it.

---

## Gotchas

- **Nothing fires or delivers yet.** `deliveryChannels` is a stored preference; creating an alert never sends anything and never triggers in this card. Don't promise notifications in the UI yet.
- **Create by ticker, not id.** You send `ticker`; the server resolves it. Unknown ticker → `400`.
- **Name is required and unique per user.** No auto-naming — the create form must collect a name; a clash returns `409`.
- **Per-user cap = 100 alerts.** The 101st create returns `409` with the cap message.
- **Code fields are English enum names, never localized.** `operator`/`frequency`/`eventType`/`type` and the channel tokens are stable keys — map to labels client-side.
- **Metric vs report fields are mutually exclusive** per `type` — see the discriminator rule; don't render metric fields for a report alert.
- **`thresholdValue` is a decimal** — send/read it as a number; it holds both large money (e.g. revenue) and small ratios.
- **Duplicate delivery-channel tokens are collapsed**, but sending **more tokens than there are channels** (3+) is rejected with `400` "Too many delivery channels."
- **PATCH is partial and rule-immutable** — omitted fields are unchanged; the alert rule can't be edited (delete + recreate).
