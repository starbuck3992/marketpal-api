# MarketPal API — Alert Limits by Subscription Tier (Frontend Integration Guide)

> Audience: the frontend engineer building the alerts UI.
> This documents how many alerts a user may have **enabled (active)** at once, based on their
> subscription, and the three small API surface changes that support it. It does **not** re-document
> alert CRUD — see [`alerts-management.md`](alerts-management.md) for creating/updating/listing alerts,
> and [`alerts-history.md`](alerts-history.md) for the notification feed.

---

## What the FE needs to do

### Required
- **Show active-alert usage against the limit.** Read the new **`alertLimit`** field from `GET /auth/me`
  and count how many of the user's alerts have `isEnabled === true` (from the `GET /alerts` list you
  already fetch). Display e.g. `"3 / 20 active alerts"`.
- **Handle "created but disabled".** `POST /alerts/metric` and `POST /alerts/report` now return
  **`createdDisabled`** in the `201` body. When `true`, the alert was **saved but left OFF** because the
  user is already at their active-alert limit. Tell the user (e.g. *"Saved — but you're at your plan's
  active-alert limit. Upgrade or free a slot to turn it on."*). The alert will come back with
  `isEnabled: false` on the next `GET /alerts`.
- **Handle the enable-limit `409`.** `PATCH /alerts/{id}` with `{ "isEnabled": true }` now returns
  **`409 Conflict`** when the user is at their limit. Show the returned message (an upgrade/free-a-slot
  prompt). The alert stays disabled.
- **`alertLimit: 0` = no subscription.** A user with no subscription (and not a Patreon member) has
  `alertLimit: 0`: they can create alerts (saved disabled) but can't enable **any** until they subscribe
  to at least Tier 1. Reflect this — e.g. disable the "active" toggle and show an upgrade prompt.

### No action needed
- **Auth is unchanged** (JWT). **`GET /alerts` is unchanged** — still a bare `AlertDto[]`; you count
  enabled alerts client-side (no new list endpoint).
- **Both new response fields are additive.** `alertLimit` and `createdDisabled` are new properties on
  existing responses; nothing you already parse changes shape.
- **Downgrades are handled server-side.** When a user's plan drops (or lapses), the backend
  automatically disables the excess alerts (keeping the newest ones). You don't call anything — just
  reflect `isEnabled` from a fresh `GET /alerts` after a plan change.

### Optional
- **Prevent the `409` round-trip:** when the user is already at `alertLimit` active alerts, disable the
  "enable" toggle in the UI up front (you have both numbers client-side) instead of letting the `PATCH`
  fail. The `409` remains the authoritative backstop.

---

## Reference

### `GET /auth/me` — new field `alertLimit`

Auth: JWT. Returns the current user. **One new field** (everything else is unchanged):

| Property | Type | Nullable | Meaning |
|---|---|---|---|
| `alertLimit` | int | no | Max alerts this user may have **enabled** at once, for their current effective plan. `0` = no subscription. |

Full response shape (for reference — only `alertLimit` is new):
```jsonc
{
  "id": "…", "discordId": "…"|null, "email": "…"|null, "username": "…",
  "globalName": "…"|null, "avatarUrl": "…"|null, "patreonMember": false,
  "plan": "Tier2"|null,        // effective plan enum name; null = no subscription
  "language": "en",
  "alertLimit": 20             // ← NEW
}
```

**`alertLimit` is dynamic** — it is derived from the user's effective plan and is server-configurable.
Current values are **no-sub = 0, Tier 1 = 2, Tier 2 = 20, Tier 3 = 100**, but **do not hardcode these** —
always read `alertLimit`. It changes when the user's plan changes (and Patreon members resolve to Tier 1).

### `POST /alerts/metric` and `POST /alerts/report` — new field `createdDisabled`

Auth: JWT. Request bodies are unchanged (see `alerts-management.md`). The `201 Created` body gains one field:

| Property | Type | Nullable | Meaning |
|---|---|---|---|
| `id` | string (Guid) | no | The created alert's id (unchanged). |
| `createdDisabled` | bool | no | **`true`** = the alert was saved but left **disabled** because the user is at their active-alert limit. **`false`** = created enabled (normal). |

```jsonc
// 201 Created
{ "id": "8f3b…", "createdDisabled": true }
```

- Creating an alert **never fails** because of the enabled-limit — it always succeeds, just possibly
  disabled. (Creation can still `409` for the flat **total-alert cap** — 200 alerts — or a duplicate
  name/rule; those are unchanged and carry a message.)

### `PATCH /alerts/{id}` — new `409` on enable-at-limit

Auth: JWT, owner-scoped. Enabling a disabled alert past the limit now returns `409`:

| Case | Response |
|---|---|
| Update applied (incl. a permitted enable) | `200 OK` — the updated `AlertDto` |
| Enabling `{ "isEnabled": true }` while at the active-alert limit | `409 Conflict` — message string (upgrade / free a slot) |
| Duplicate name | `409 Conflict` — message string (unchanged) |
| Not the caller's alert | `404 Not Found` (unchanged) |
| Invalid input | `400 Bad Request` (unchanged) |

- **Disabling** (`{ "isEnabled": false }`) and **re-saving an already-enabled** alert never hit the limit.
- Only a **disabled → enabled** transition is gated.

---

## ⚠️ Gotchas & surprising behavior — READ THIS

1. **Never hardcode the limits.** `alertLimit` is config-driven and plan-dependent — read it from
   `/auth/me` every time. It also changes live when the user upgrades/downgrades (re-fetch `/auth/me`
   after a plan change).
2. **The create path gives you a machine-readable signal (`createdDisabled`); the enable path does
   not.** `PATCH` returns `409` with a **message string** for *both* the enable-limit and duplicate-name
   cases — there is currently **no code field** to distinguish them programmatically. If you need to
   branch (e.g. show an *upgrade* CTA specifically for the limit case), match on the message text for now,
   or ask BE to add an error code. *(Flagged to the owner as a possible follow-up.)*
3. **Downgrade disables alerts silently, keeping the newest ones.** After a plan drop or a payment lapse,
   some previously-enabled alerts will come back `isEnabled: false` on the next `GET /alerts` (the backend
   keeps the newest N by creation date, disables the rest; no-sub disables all). Reflect `isEnabled` from
   a fresh fetch — don't cache the enabled state across a plan change.
4. **`alertLimit: 0` still allows creating alerts.** No-sub users build up their alert configs (all
   disabled); they just can't turn any on. This is intentional so their setup survives until they
   subscribe. Surface it as "upgrade to activate," not "you can't create alerts."
5. **Usage is computed client-side.** There's no server "usage" field — count `isEnabled` alerts from the
   `GET /alerts` array you already have. (A newly-created disabled alert counts as 0 toward usage.)

---

## Suggested FE display rules

- **Usage badge:** `"{enabledCount} / {alertLimit} active"` — where `enabledCount` = alerts with
  `isEnabled === true`. When `enabledCount >= alertLimit`, style it as "at limit."
- **Create result:** on `createdDisabled: true`, toast *"Saved. You're at your {plan} active-alert limit —
  upgrade or free a slot to activate it."*
- **Enable toggle:** disable it (with a tooltip/upgrade CTA) when `enabledCount >= alertLimit`; on a
  `409` from `PATCH`, fall back to the same message.
- **No-sub (`alertLimit === 0`):** show all alert toggles as off + a prominent "Subscribe to activate
  alerts" prompt; still allow creating.
