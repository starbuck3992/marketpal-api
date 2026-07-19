# Alerts — delivery-channel link validation + failure reason (FE integration)

> Audience: the FE engineer building **alert create/edit** and the **alert history feed**.
> Small additive change on top of two existing surfaces:
> - **Create / edit** — [`alerts-management.md`](alerts-management.md): a new **`400`** when a chosen
>   delivery channel isn't linked to the account.
> - **History** — [`alerts-history.md`](alerts-history.md): a new **`lastError`** field on each fire so the
>   feed can show *why* a delivery failed.
>
> Nothing else about those endpoints changed. No new endpoints.

---

## Why this exists

A user can pick **Email** and/or **Discord** as an alert's delivery channels — but an account might have
only one of them linked (email-only login, or Discord-only login). Previously you could create an alert on
a channel the account can't receive on; the alert would fire and then **fail to deliver forever** (a
not-linked failure is terminal — it is never retried). This change **rejects that up front** and, when a
failure slips through anyway, **tells you why** in the history feed.

---

## What the FE needs to do

### Required
- **Catch a new `400`** on **all three** of `POST /alerts/metric`, `POST /alerts/report`, and
  `PATCH /alerts/{id}` when the request's `deliveryChannels` includes a channel the account hasn't linked.
  Body is a **plain message string** naming the channel (same body style as the existing `400`/`409`s):
  - `"Email is not linked to your account. Link it first or choose a different delivery channel."`
  - `"Discord is not linked to your account. Link it first or choose a different delivery channel."`

  It is **all-or-nothing**: if *any* selected channel is unlinked, the **whole** create/update is rejected
  and nothing is saved. Surface the message and keep the user on the form.
- **Render `lastError`** on the history feed (`GET /alerts/fires`). It's a new nullable string on each item
  — a human-readable reason the last delivery attempt had a problem. Show it on **`Failed`** rows (e.g.
  *"Discord not connected"*). Display **verbatim**; do not parse it.

### No action needed
- **`lastError` is additive.** Existing `GET /alerts/fires` parsing is unaffected — it's one extra optional
  field; old rows / clean deliveries simply have `lastError: null`.
- **Auth, request shapes, success shapes are unchanged.** `deliveryChannels` is the same `string[]` of
  `Email`/`Discord` tokens; `201`/`200` responses are identical to before.
- **The fire-time safety net is server-side.** Even if a not-linked alert somehow exists (e.g. the user
  unlinks a channel *after* creating the alert), the delivery engine marks that fire `Failed` with the
  reason in `lastError` — you don't need to detect or prevent that case yourself.

### Optional (recommended UX)
- **Pre-empt the `400`** using `GET /auth/me`: it returns `email` and `discordId` (both nullable). A channel
  is linked iff its field is non-null. Disable / hide the checkbox for an unlinked channel and show a
  *"Link Discord to use this channel"* CTA (deep-link to `POST /auth/link/discord` / `POST /auth/link/email`
  flows). This turns the `400` into a dead-man's-switch you rarely hit.
- **Localize labels.** The `400` message and `lastError` string are **server English** (not localized).
  If you show them to `cs` users, map the known cases to your own copy; otherwise display as-is.

---

## How to know which channels are linked

From `GET /auth/me` → `CurrentUserDto` (already in use for the profile):

| Field | Type | Linked when |
|---|---|---|
| `email` | string \| null | `email != null` → **Email** channel is deliverable |
| `discordId` | string \| null | `discordId != null` → **Discord** channel is deliverable |

An account always has at least one of the two (you can't exist without a login), but it may not have both.

---

## Endpoint changes

### `POST /alerts/metric` · `POST /alerts/report` · `PATCH /alerts/{id}`

No request/response shape change. **One new `400` case** added to the existing error set:

| Status | When | Body (plain string) |
|---|---|---|
| `400` **(new)** | a selected `deliveryChannels` entry isn't linked to the account | `"<Channel> is not linked to your account. Link it first or choose a different delivery channel."` |

- `<Channel>` is `Email` or `Discord`. If **both** selected channels are unlinked, you get the message for
  the **first** one in the list — the request is rejected as a whole either way.
- This sits alongside the existing `400`s (validation) and `409`s (duplicate name/rule, alert cap,
  active-alert tier limit). All `400`/`409` bodies remain **raw message strings** — surface the string, do
  not expect a `{ code, message }` object.
- On `PATCH`, the check runs **only when you send `deliveryChannels`**. Omitting it (editing just
  `name`/`isEnabled`/`generateAiSummary`) never triggers this `400`.

### `GET /alerts/fires` — new field `lastError`

One field added to every item in the paged history response (see [`alerts-history.md`](alerts-history.md)
for the full shape). Inserted between `status` and `triggeredAt`:

```jsonc
{
  // …unchanged fields…
  "status": "Failed",
  "lastError": "Discord not connected",   // NEW — string | null
  "triggeredAt": "2026-07-18T09:12:00Z"
}
```

| Property | Type | Nullable | Meaning |
|---|---|---|---|
| `items[].lastError` | string | **yes** | Human-readable diagnostic of the **most recent delivery attempt's** problem. `null` when the last attempt was fully clean. Free text — **display verbatim, don't parse.** |

**When it's set (by `status`):**
| `status` | `lastError` |
|---|---|
| `Sent` | usually `null`. **Non-null = partial success** — delivered to ≥1 channel, but another channel had this problem (e.g. `"Discord not connected"` while Email went through). |
| `Pending` | `null`, **or** the transient reason it's waiting to retry (e.g. `"Discord: rate-limited (deferred to next run)"`, an HTTP 5xx). |
| `Failed` | the reason(s) delivery gave up. Not-linked → `"Email not connected"` / `"Discord not connected"`; multiple issues are joined with `"; "`; `"no deliverable channel"` / `"user not found"` are possible. |

**Example values** (illustrative — treat as opaque text):
- `"Discord not connected"`
- `"Email not connected; Discord not connected"`
- `"Discord: rate-limited (deferred to next run)"`
- `"Email: Resend HTTP 429"`

---

## Gotchas

1. **All-or-nothing on create/edit.** One unlinked channel rejects the whole request — you don't get a
   partial "created with Email only". Fix the selection and resubmit.
2. **`lastError` is not "Failed-only".** A `Sent` row can carry a `lastError` when delivery was *partial*
   (one channel worked, another didn't). Decide per-status how you frame it: on `Sent` it's a soft note, on
   `Failed` it's the cause. Don't assume `lastError != null` ⇒ failed.
3. **Free-text, English, ≤500 chars, may be multi-part.** It's a `"; "`-joined, server-truncated diagnostic
   for humans — render it, don't branch on its contents. If you want reliable machine logic, branch on
   `status` (and on link state from `/auth/me`), not on the `lastError` string.
4. **The `400` message and `lastError` are not localized.** Same policy as the alert code-fields — server
   English. Map to `cs` copy client-side if you need it.
5. **Link state can change after creation.** A user who unlinks Discord later will have existing
   Discord alerts start failing (`Failed` + `"Discord not connected"`), even though they passed validation
   at create time. The history `lastError` is how the user sees that; consider surfacing it prominently.
6. **The `400` names only the channel** — it does not tell you the account's overall link state. Read
   `/auth/me` for that (see the table above) rather than inferring it from the error string.
