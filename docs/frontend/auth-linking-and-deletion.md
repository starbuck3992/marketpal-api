# MarketPal API — Account Linking & Deletion (Frontend Integration Guide)

> Audience: the frontend engineer (and their AI agents) building the account/settings screens.
> This document is the **contract** for three new `AuthController` endpoints — link a second login
> method to an existing account, and delete (anonymize) an account. It covers every request/response
> property, every status code, and the non-obvious behavior around the "no account merging" rule.

---

## What the FE needs to do

### Required
- **"Add email + password" screen** for a Discord-only user → `POST /auth/link/email` with `{ email, password }`.
  - On `200`, refresh your user state from the response body (it's the usual user object; `email` is now set).
  - Show the returned message on `400` (invalid email / weak password) and `409` (this account already has an email, or the email belongs to another account).
- **"Link Discord" button** for an email-only user → run the **same Discord OAuth flow you already use for login** to obtain a `code`, then `POST /auth/link/discord` with `{ code, redirectUri }`.
  - On `200`, refresh user state (now `discordId`, `avatarUrl`, `globalName`, and possibly `patreonMember`/`plan` are populated).
  - Handle `409` (this account already has Discord, or that Discord identity belongs to another account).
- **"Delete account" action** → `DELETE /auth/me` (no body).
  - **Guard against misclicks — required:** the user must type the exact word `DELETE` (all caps, case-sensitive, trimmed) into a text field before the confirm button becomes enabled. A single click must never trigger the deletion. This is a **FE-only** safeguard — the API deletes immediately on the authenticated call and does **not** enforce any typed confirmation, so the gate has to live in the UI.
  - On `204`, the auth cookie is **cleared server-side** → treat the user as logged out: clear local state and redirect to the logged-out landing/login page.
  - On `409` (active subscription), route the user to **cancel their subscription first** (the existing customer-portal flow), then let them retry.
- **Gate which button you show** from `GET /auth/me`: offer "Add email" only when `email == null`; offer "Link Discord" only when `discordId == null`. A user with both has nothing to link.

### No action needed
- **Auth is unchanged.** These endpoints use the existing httpOnly `token` cookie. The two link endpoints **refresh that cookie for you**; you don't read or write it. Existing `/auth/login`, `/auth/register`, `/auth/discord`, `/auth/me` are untouched.
- **The `200` body of both link endpoints is the exact `AuthResultDto` you already parse** from login/register/discord — reuse your existing user-state model. No new response shape to learn.

### Optional
- After a successful `link/discord`, `patreonMember` and `plan` can flip on (the Patreon Discord role is honored on link). If you cache entitlement client-side, refresh it from the `200` body (or re-call `/auth/me`) so the UI reflects the new plan immediately.

---

## Table of contents
1. [Conventions (auth, casing, errors)](#conventions)
2. [`POST /auth/link/email`](#post-authlinkemail)
3. [`POST /auth/link/discord`](#post-authlinkdiscord)
4. [`DELETE /auth/me`](#delete-authme)
5. [Response shape — `AuthResultDto`](#response-shape--authresultdto)
6. [⚠️ Gotchas & surprising behavior — READ THIS](#-gotchas--surprising-behavior)
7. [User stories & expected flows](#user-stories--expected-flows)

---

## Conventions

### Auth
- **All three endpoints require a valid JWT** — the existing httpOnly `token` cookie (sent automatically by the browser). The acting user is derived from the token; you never pass a user id.
- Missing/invalid/expired token → **`401 Unauthorized`** (no body).
- The two link endpoints **re-issue the `token` cookie** on success (same httpOnly cookie, refreshed expiry). `DELETE /auth/me` **clears** it.

### JSON casing
- Responses are **camelCase** (`System.Text.Json` default). Property names below are shown exactly as the FE receives them.

### Error model
| Status | Meaning | Body |
|---|---|---|
| `200` | Link succeeded | `AuthResultDto` (see §5) |
| `204` | Account deleted | (none) |
| `400` | Validation failure (link/email only) | a **plain JSON string**, e.g. `"Email is not valid."` |
| `401` | No/invalid JWT | (none) |
| `409` | Conflict (already linked / identity in use / active subscription) | a **plain JSON string**, e.g. `"Email is already in use."` |

> ⚠️ **Error-body shape differs from `/auth/login` and `/auth/discord`.** Those two return a
> structured `{ "error": "…" }` object. These three link/delete endpoints return the message as a
> **bare JSON string** (matching `/auth/register` and `/auth/change-password`). Don't assume an
> `{ error }` wrapper here — read the body as a string.

---

## `POST /auth/link/email`

Add an email + password login to the **currently authenticated** account (typically a Discord-only user who wants a password login too). Does **not** create a new user.

**Auth:** JWT required.

### Request body
| Field | Type | Required | Constraints |
|---|---|---|---|
| `email` | string | yes | Must be a syntactically valid email. Stored lowercased/trimmed. Max 254 chars. |
| `password` | string | yes | Min **8** chars, must contain **at least one letter and one digit**. |

```json
{ "email": "trader@example.com", "password": "hunter2steel" }
```

### Responses
| Status | Body | Meaning |
|---|---|---|
| `200` | `AuthResultDto` | Linked. `email` is now populated; the `token` cookie is refreshed. |
| `400` | `"Email is not valid."` | `email` failed format validation. |
| `400` | `"Password must be at least 8 characters and contain a letter and a digit."` | Weak password. |
| `409` | `"This account already has an email login."` | Caller already has an email — nothing to link (no email swap here). |
| `409` | `"Email is already in use."` | Another account owns this email. **No merge** — see gotchas. |
| `401` | (none) | Not authenticated. |

---

## `POST /auth/link/discord`

Link a Discord account to the **currently authenticated** account (typically an email-only user), via the same OAuth authorization-code flow as `/auth/discord` login. Does **not** create a new user.

**Auth:** JWT required.

### Request body
| Field | Type | Required | Notes |
|---|---|---|---|
| `code` | string | yes | Discord OAuth authorization code obtained from the Discord authorize redirect. |
| `redirectUri` | string | yes | Must match the `redirect_uri` used to obtain `code` (and a registered Discord redirect). |

```json
{ "code": "abc123fromdiscord", "redirectUri": "https://app.marketpal.io/auth/discord/callback" }
```

### Behavior on success
- Sets `discordId`, and copies the Discord **global name** → `globalName` and **avatar** → `avatarUrl`.
- **Keeps the user's existing `username`** (it is *not* overwritten with the Discord username).
- If the user holds the Patreon guild role, the Patreon entitlement is granted (so `patreonMember` → `true` and `plan` may become `Tier1` unless a paid Stripe plan already dominates).
- Refreshes the `token` cookie.

### Responses
| Status | Body | Meaning |
|---|---|---|
| `200` | `AuthResultDto` | Linked. `discordId`/`avatarUrl`/`globalName` populated; `patreonMember`/`plan` may change. |
| `409` | `"This account already has Discord linked."` | Caller already has a Discord identity. |
| `409` | `"This Discord account is already linked to another user."` | That Discord identity belongs to another account. **No merge** — see gotchas. |
| `401` | (none) | Not authenticated. |

> A bad/expired `code` or a failed Discord token exchange surfaces as a `5xx` (same as the existing
> `/auth/discord` login path) — treat it as a transient "couldn't reach Discord, try again."

---

## `DELETE /auth/me`

Delete the currently authenticated account by **anonymization**: all identifiers are scrambled to random `deleted_*` values, the password is cleared, entitlement is revoked, and the account's alerts are disabled. The user's other rows (portfolio, watchlists) are kept but are no longer reachable (the account can't log in).

**Auth:** JWT required. **No request body.**

> **Client-side confirmation is required (misclick guard).** Before calling this endpoint, the FE
> must make the user type the exact word `DELETE` (all caps, case-sensitive) into a confirmation
> field; keep the confirm button disabled until it matches. The API does **not** enforce this — it
> deletes on the authenticated call — so a single stray click would otherwise wipe the account.

### Responses
| Status | Body | Meaning |
|---|---|---|
| `204` | (none) | Deleted. The `token` cookie is cleared — the user is now logged out everywhere. |
| `409` | `"Cancel your active subscription before deleting your account."` | An active subscription exists (`Active`/`Canceling`/`PastDue`). Cancel it first, then retry. |
| `401` | (none) | Not authenticated. |

---

## Response shape — `AuthResultDto`

The `200` body of **both** link endpoints (identical to login/register/discord):

| Field | Type | Nullable | Meaning |
|---|---|---|---|
| `id` | string (GUID) | no | The user id. |
| `discordId` | string | **yes** | Discord snowflake, or `null` if no Discord linked. |
| `email` | string | **yes** | Lowercased email, or `null` if no email login. |
| `username` | string | no | Always present. |
| `globalName` | string | **yes** | Discord global display name (only set when Discord is linked). |
| `avatarUrl` | string | **yes** | `https://cdn.discordapp.com/avatars/{discordId}/{avatar}.png`, or `null` when there's no Discord id or no avatar. |
| `patreonMember` | boolean | no | `true` when the Patreon guild role is held. |
| `plan` | string | **yes** | One of `"Tier1"`, `"Tier2"`, `"Tier3"`, or `null` (no active entitlement). Serialized as the enum **name**, not a number. |

```json
{
  "id": "3f1c…",
  "discordId": "9876543210",
  "email": "trader@example.com",
  "username": "coolinvestor",
  "globalName": "Cool Investor",
  "avatarUrl": "https://cdn.discordapp.com/avatars/9876543210/abc123.png",
  "patreonMember": true,
  "plan": "Tier1"
}
```

---

## ⚠️ Gotchas & surprising behavior

1. **No account merging — a `409` on link is resolved only by deleting the other account.** If the email/Discord the user is trying to add already belongs to a *different* account, there is **no merge**. The user must log into that other account and `DELETE /auth/me` it (which frees the identifier), then come back and link. There is no merge endpoint and none is planned.
2. **Deleting frees the identifier for reuse.** After `DELETE /auth/me`, the account's real email/Discord are scrambled away, so that email address / Discord identity becomes available to register or link again. This is what makes the flow in (1) work.
3. **Delete is anonymization, not a hard delete, but the account is unrecoverable.** The row remains as a `deleted_*` tombstone; the password is cleared and the JWT is invalidated immediately (see 4). There is no "undo" and no way to log back into a deleted account.
4. **A deleted account's session dies on the very next request — everywhere.** Any other tab/device still holding the old cookie will get `401` on its next call (the token no longer resolves to a live user). After a `204`, drop all client state.
5. **Delete can be blocked by billing.** `409` means an active subscription (`Active`/`Canceling`/`PastDue`) is attached. `Canceled`/`Incomplete`/`Unpaid` do **not** block. There is no auto-cancel — send the user through the existing cancel/customer-portal flow first.
6. **`link/discord` keeps the username but may change the plan.** The user's chosen `username` is preserved (only `globalName`/`avatarUrl` come from Discord), but `patreonMember`/`plan` can turn on if they hold the Patreon role — re-render entitlement-gated UI from the `200` body.
7. **The `token` cookie is httpOnly** — you cannot read it in JS. Drive all UI state from `GET /auth/me` (and the link endpoints' `200` bodies), not from the cookie.

---

## User stories & expected flows

**Discord user adds a password login**
1. User (Discord-only, `email == null`) opens Settings → "Add email login", enters email + password.
2. `POST /auth/link/email` → `200`. UI now shows both login methods; user can log in with either next time.

**Email user links Discord (and gets the Patreon perk)**
1. User (email-only, `discordId == null`) clicks "Link Discord" → your existing Discord OAuth redirect → you receive `code`.
2. `POST /auth/link/discord { code, redirectUri }` → `200` with `discordId` set and, if they hold the Patreon role, `patreonMember: true` / `plan: "Tier1"`. Refresh entitlement UI from the body.

**"Email already in use" → delete the other account → link**
1. `POST /auth/link/email` → `409 "Email is already in use."`
2. Tell the user that email belongs to another account and there's no merge. They log into that other account → `DELETE /auth/me` (frees the email) → log back into the first account → retry the link → `200`.

**Delete account**
1. User clicks "Delete my account" → open a confirmation modal that requires them to **type `DELETE`** (all caps) to enable the confirm button. The API does not double-confirm, so this typed gate is the only protection against a misclick.
2. On confirm, `DELETE /auth/me`. If `409`, surface "cancel your subscription first" and link them to billing; after cancel, retry. On `204`, clear all local state and redirect to the logged-out home.

---

*Backend reference: `AuthController` (`POST /auth/link/email`, `POST /auth/link/discord`, `DELETE /auth/me`), `LinkEmailHandler`, `LinkDiscordHandler`, `DeleteAccountHandler`. Branch: `feature/auth-linking-and-deletion`.*
