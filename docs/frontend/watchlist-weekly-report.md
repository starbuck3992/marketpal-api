# Watchlist Weekly Report — localization + per-stock positioning (FE integration)

What changed for the frontend in the watchlist weekly report. **No endpoints, routes, request shapes, or status codes changed.** Two things changed inside the report **content**:

1. The report prose is now returned in **the user's language** (`en` / `cs`), not always English.
2. Each stock item may now carry a new optional field **`positioningNote`**.

---

## Endpoints (unchanged — for reference)

| Method | Path | Auth | Notes |
|---|---|---|---|
| `POST` | `/reports/watchlist/{watchlistId}/weekly` | JWT | Generate (or return cached) the previous completed week's report. `201` freshly generated · `200` already existed (cached, free) · `402 { balance, required }` insufficient tokens · `404` watchlist not the caller's · `400` empty watchlist. Body: `{ id, report }` (`report` is the DTO below). |
| `GET` | `/reports/watchlist/{watchlistId}` | JWT | List this watchlist's reports (summaries, no content): `[{ id, type, watchlistId, periodStart, periodEnd, createdAt }]`. |
| `GET` | `/reports/{id}` | JWT | Full report: `{ type, content }` where `content` is the DTO below (for `type = "WatchlistWeekly"`). `404` if not the caller's. |

Report is cached per `(user, watchlist, week)` — one report per watchlist per completed week (Mon–Sun).

---

## Response content: `WatchlistWeeklyReportDto`

```jsonc
{
  "weekStart": "2026-06-22",          // DateOnly (YYYY-MM-DD)
  "weekEnd":   "2026-06-28",          // DateOnly
  "summary":   "…",                   // prose synthesis of the week — LOCALIZED (see below)
  "stocks":    [ StockReportItem ],   // only stocks with notable weekly activity (top ~10)
  "quietStocks": ["MSFT","KO"]        // tickers in the watchlist with no notable activity this week
}
```

### `StockReportItem`

| Field | Type | Notes |
|---|---|---|
| `ticker` | string | e.g. `"AAPL"` |
| `priceChangePct` | number | week price move %, e.g. `-3.42` |
| `headline` | string | 1-line synthesis — **localized** |
| `drivers` | string[] | events explaining the move — **localized** |
| `outlook` | string | **`"Bullish"` \| `"Bearish"` \| `"Neutral"` — ALWAYS these exact English values. Never localized. Key your UI on these literals.** |
| `watchPoints` | string[] | upcoming things to watch — **localized** |
| `positioningNote` | string \| **null** | **NEW.** 1–2 factual sentences on how the week's price sits vs the user's own buy/sell target + reason. **`null`/absent** when the user set no metadata on that watchlist stock. **Localized.** |

---

## Behaviors & scenarios

- **Language.** All prose (`summary`, `headline`, `drivers`, `watchPoints`, `positioningNote`) is in the report owner's language at generation time. `cs` users get Czech; everyone else gets English. `outlook` is the **only** field that stays English (it's a code, not prose).
  - **Gotcha:** language is baked in at generation time and the report is cached per week. If a user switches language *after* a week's report was generated, that cached report stays in the original language; the next week's report picks up the new language. Don't expect a language toggle to re-translate an existing report.
- **`positioningNote`.**
  - Present only when the user filled at least one of `sellTarget` / `buyTarget` / `note` / `reason` on that stock in the watchlist.
  - It is **pure data / observation** — distance or % from their target, movement toward/away from it, framed by their reason (`Buy` = watching for entry, `Sell` = watching for exit, `Hold` = owns it, `Watch` = interest). **It never gives advice** (no "should buy/sell", no "good entry"). Render it as neutral context, e.g. under a "For you" label.
  - Treat as optional: hide the element entirely when `null`.
- **No metadata anywhere** → every `positioningNote` is `null`; the report is exactly as before (just possibly localized).
- **Empty week (no activity for any stock)** → `stocks` is `[]`, `quietStocks` lists all tickers, and `summary` is a single localized "no data this week" sentence. Still a valid `200`/`201`.
- **Backward compatibility:** reports generated before this change have no `positioningNote` key → it deserializes as `null`. No FE migration needed.

## What did NOT change
- Routes, HTTP methods, request bodies, status codes, the `402 { balance, required }` shape, the token cost, pagination/listing.
- `WatchlistWeeklyReportDto` / `ReportSummaryDto` field names and types (only the additive nullable `positioningNote`).
