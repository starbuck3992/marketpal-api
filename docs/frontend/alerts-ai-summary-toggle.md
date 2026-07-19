# MarketPal API — Report-Alert AI-Summary Toggle (Frontend Integration Guide)

> Audience: the frontend engineer building the alerts UI.
> This documents a small, additive change: report-event alerts (earnings + insider) now carry a
> **"generate AI summary"** switch (default ON). It affects the alert **create/edit** forms only.
> For the rest of alert CRUD see [`alerts-management.md`](alerts-management.md); for the tier limits
> see [`alerts-tier-limits.md`](alerts-tier-limits.md).

---

## What the FE needs to do

### Required
- **Add a "Generate AI summary" toggle** to the **report-alert** create + edit forms (earnings and
  insider alerts). It should default **ON**.
  - **Create:** send `generateAiSummary` (bool) in the `POST /alerts/report` body. Omitting it defaults
    to `true` on the backend.
  - **Edit:** send `generateAiSummary` (bool) in the `PATCH /alerts/{id}` body to change it.
- **Reflect the current value** from `AlertDto.generateAiSummary` (bool?) when rendering a report alert.

### No action needed
- **Metric alerts are unchanged** — no toggle. `AlertDto.generateAiSummary` is **`null`** for metric
  alerts (see gotcha #1); don't render the toggle for them.
- **Both fields are additive.** `generateAiSummary` is a new optional property on the two request bodies
  and a new property on `AlertDto`; nothing you already parse changes shape.
- **Existing report alerts already have it `true`** (AI on) — no migration action on the FE.
- **The AI summary itself is delivered inside the notification** (the email / Discord DM). There is
  nothing new to render in-app for it; the toggle only controls whether that delivered message includes
  the AI prose.

### Optional
- Explain the toggle in the UI, e.g. *"Include an AI-written summary in the notification (estimate-vs-
  actual analysis for earnings; insider-activity context for insider filings). Off = raw info only."*

---

## Reference

### `POST /alerts/report` — new body field

Auth: JWT. Creates a report-event alert. **One new optional field** (rest unchanged — see `alerts-management.md`):

| Field | Type | Required | Default | Meaning |
|---|---|---|---|---|
| `generateAiSummary` | bool | no | `true` | Whether the delivered earnings/insider notification includes an AI summary. |

```jsonc
// POST /alerts/report
{ "ticker": "AAPL", "eventType": "Earnings", "deliveryChannels": ["Email"], "name": "AAPL earnings",
  "generateAiSummary": false }
```

### `PATCH /alerts/{id}` — new body field

Auth: JWT, owner-scoped. Partial update — only the fields you send are applied.

| Field | Type | Required | Meaning |
|---|---|---|---|
| `generateAiSummary` | bool | no | Sets the toggle. **Omit** to leave it unchanged. |

```jsonc
// PATCH /alerts/{id}
{ "generateAiSummary": true }   // 200 → the updated AlertDto
```

### `AlertDto` — new response field (GET `/alerts`, GET `/alerts/{id}`, PATCH response)

| Property | Type | Nullable | Meaning |
|---|---|---|---|
| `generateAiSummary` | bool | **yes** | For **report** alerts: whether delivered notifications include an AI summary. **`null` for metric alerts** (not applicable). |

```jsonc
// AlertDto (report alert)
{ "id": "…", "type": "ReportEvent", "ticker": "AAPL", "name": "AAPL earnings",
  "isEnabled": true, "deliveryChannels": ["Email"], "eventType": "Earnings",
  "generateAiSummary": true, "createdAt": "2026-07-15T…Z" }
```

---

## ⚠️ Gotchas

1. **`generateAiSummary` is report-only.** It's `null` on every **metric** alert's `AlertDto` — treat
   null as "not applicable" and hide the toggle. It's only meaningful for `type === "ReportEvent"`
   (`eventType` Earnings or Insider).
2. **Opt-out model (default true).** Omitting the field on create → AI on. So a user only ever *turns it
   off* explicitly. New report alerts and all existing ones are `true` unless changed.
3. **PATCH is partial.** Omitting `generateAiSummary` in a `PATCH` leaves it unchanged (same as the other
   editable fields). Send it only when the user actually flips the toggle.
4. **The summary never appears in a GET response.** The AI prose is generated at delivery time and goes
   into the email/Discord message only — it is *not* on `AlertDto` or the `/alerts/fires` history row.
   The toggle just decides whether that delivered message carries it.
5. **Metric create is untouched.** `POST /alerts/metric` has no `generateAiSummary` field — don't send it.
