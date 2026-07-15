# Third-Party Integration Principles

How to bolt a new external service (API, SDK, or outbound sender) onto the API without leaking it across layers.
Applies to: coding agent + reviewer + humans

> This is the GENERIC external-service pattern. For the FMP **data source** specifics (CSV, decimals, restatement) see [fmp-integration.md](fmp-integration.md) — FMP is one instance of this pattern.
> Related: [architecture.md](architecture.md) (layer boundary + DI table) · [shared-utilities.md](shared-utilities.md) · [data-parsing.md](data-parsing.md) · [code-review.md](code-review.md) · [feature-workflow.md](feature-workflow.md)

Existing integrations that define the house pattern — copy the closest one:

| Provider | Interface (Application) | Impl (Infrastructure) | Registered as |
|---|---|---|---|
| FMP (data) | `IFmpClient` | `ExternalApis/FinancialModelingPrep/FmpClient` | `AddHttpClient` |
| Discord (OAuth) | `IDiscordAuthService` | `ExternalApis/Discord/DiscordAuthService` | `AddHttpClient` |
| Discord (bot DMs) | `IDiscordNotifier` | `ExternalApis/Discord/DiscordBotNotifier` | `AddHttpClient` (secret `Discord:BotToken`) |
| Resend (email) | `IEmailSender` | `ExternalApis/Resend/ResendEmailSender` | `AddHttpClient` (secret `Resend:ApiKey`) |
| Anthropic (LLM) | `IAnthropicClient` | `ExternalApis/Anthropic/AnthropicClientWrapper` | `AddSingleton` |
| Anthropic (translate) | `ITranslationService` | `ExternalApis/Anthropic/AnthropicTranslationService` | `AddSingleton` |
| Stripe (billing) | `IStripeService` | `ExternalApis/Stripe/StripeService` | `AddSingleton` + `Configure<StripeOptions>` |

---

## 1. The non-negotiable shape

Every external service is reached through an **Application-layer interface**; the concrete client lives in **Infrastructure** and is the ONLY thing that touches the vendor SDK/HTTP.

```
Application/Common/Interfaces/I{Provider}{Role}.cs   ← the seam handlers depend on
Infrastructure/ExternalApis/{Provider}/{Impl}.cs     ← the ONLY place the SDK/HttpClient lives
Infrastructure/DependencyInjection.cs                ← one registration line
appsettings*.json                                    ← config section; secrets gitignored
```

**MUST:**
- Define the capability as an `I*` interface in `src/MarketPal.Application/Common/Interfaces/` (name by role, not vendor where practical — `ITranslationService`, not `IOpenAiClient`, so the provider can be swapped: OpenAI → any). Vendor-specific single-purpose clients may keep the vendor name (`IFmpClient`, `IStripeService`).
- Put the implementation under `src/MarketPal.Infrastructure/ExternalApis/{Provider}/`. One folder per provider.
- Handlers depend on the **interface only**. A handler, controller, or Domain type that references the vendor SDK, `HttpClient`, or a concrete client is a **layer violation** ([architecture.md](architecture.md) §1).

**NEVER:**
- `new HttpClient()` anywhere. Use the typed client (`AddHttpClient`) or the SDK's client.
- Reference the vendor SDK or model/endpoint strings from `Application` or `Domain`.
- Return a vendor SDK type across the interface — map to a plain DTO/`record` the Application owns (mirrors the FMP "internal DTO never leaves Infrastructure" rule).

---

## 2. Which DI lifetime?

```
Is it an HTTP API you call yourself (you own the requests)?
  └─ YES → services.AddHttpClient<IFoo, Foo>(c => c.BaseAddress = new Uri(config["Foo:BaseUrl"] ?? "..."));
           (IHttpClientFactory manages pooling/lifetime. See IFmpClient, IDiscordAuthService.)
Is it a vendor SDK client / stateless service (hashing, JWT, an SDK that owns its own transport)?
  └─ YES → services.AddSingleton<IFoo, Foo>();   (see IStripeService, IAnthropicClient, ITranslationService)
Does it need a per-request scoped dependency (e.g. DbContext, the current user)?
  └─ YES → services.AddScoped<IFoo, Foo>();       (rare for external services)
```

- Options bound from config → `services.Configure<FooOptions>(configuration.GetSection(FooOptions.SectionName));` (see `StripeOptions`). Use an options class when there are 3+ settings.
- Registration goes in `src/MarketPal.Infrastructure/DependencyInjection.cs` (`AddInfrastructure`), against the interface, never the concrete type. See the DI table in [architecture.md](architecture.md) §6.

---

## 3. Config & secrets

- Group settings under a provider section in `appsettings.json`: `"Foo": { "BaseUrl": "...", "Model": "..." }`. Non-secret defaults (base URLs, model names) live here.
- **Secrets** (API keys, signing secrets) live ONLY in `appsettings.Development.json` (gitignored) locally and in env vars in Cloud Run. `__` maps to `:` (`Foo__ApiKey` → `Foo:ApiKey`).
- Read the key ONCE in the constructor into a field; throw `InvalidOperationException` if it's missing (fail fast at startup, see `FmpClient`). NEVER read a secret deeper in the call path, NEVER log it, NEVER commit a real key.
- Config keys are case-insensitive in .NET, but pick ONE canonical casing per section and use it consistently (`Foo:ApiKey`) — mixed casing is a smell (`fmp:` vs `Fmp:` already drifted; don't add more).

---

## 4. Resilience & error strategy

External calls fail. Decide the failure mode PER capability and make it explicit:

```
Is the call on the user's critical path AND the feature is meaningless without it?
  └─ YES → surface a typed failure (result flag / outcome enum), let the handler map it
           (e.g. Stripe checkout failing → a real error to the user).
  └─ NO  → fail-soft: return []/null/false and let the caller degrade gracefully
           (e.g. FMP outage returns [] so the API never 500s; price-reaction fetch is best-effort).
```

- HTTP timeouts MUST be bounded. A long-running call (LLM) sets its own generous timeout on the client (`AnthropicClientWrapper` uses a 5-min `HttpClient` timeout); a data call uses the default. NEVER an unbounded wait.
- Retries: only for idempotent GETs / transient 5xx-429. NEVER blind-retry a non-idempotent write (a payment, a sent message) — see §5 idempotency.
- Keep the client resilient (catch → typed failure); let the **handler** decide what an empty/failed result means. Don't let a vendor exception bubble into a 500 for a non-critical feature.
- Verify inbound webhooks (Stripe): validate the signature against the signing secret before trusting the payload; dedupe by the event id (`StripeWebhookEvent`) so a redelivered webhook is processed once.

---

## 5. Outbound senders (email, Discord/Slack messages, SMS) — extra rules

These are writes to the outside world. Getting them wrong means spam, double-charges of the user's trust, or a 500 on an unrelated action. Near-term: transactional **email** and **Discord messaging**.

**MUST:**
- **Off the request path.** Do NOT send inline in a controller/handler that serves a user request. Enqueue and send from the **Worker** (`src/MarketPal.Worker`, `JobRunner` + `SendInNewScope`; see [Worker CLAUDE.md](../../src/MarketPal.Worker/CLAUDE.md)). A user action returns as soon as the intent is recorded; delivery happens async.
- **Idempotency.** A retry MUST NOT re-send. Key each message by a stable id (e.g. `(UserId, MessageType, TargetId)` or an outbox row id) and record "sent" so a re-run is a no-op — same discipline as `dashboard_reads` `ON CONFLICT` ([database.md](database.md) §5).
- **Fail-soft for the triggering action.** A failed/queued notification MUST NOT fail the user action that triggered it. Record the send intent; a delivery failure is retried by the worker, not surfaced as a 500.
- **Respect provider rate limits.** Batch / throttle; back off on 429. Discord and email providers both cap send rate.
- **Templates** live in one place (a templates folder or the sender), not string-concatenated at each call site. Localize with the user's `Language` (`en`/`cs`) where the message is user-facing — reuse the language preference, don't re-derive it.
- **No PII in logs.** Log the message id + outcome, never the recipient address or body.

**Decision:**
```
Sending something outward as a side effect of a user action?
  ├─ record intent synchronously (cheap, in the request)
  └─ deliver from the Worker: idempotent, retried, rate-limited, template-based, no PII logged
```

The interface still lives in `Application/Common/Interfaces` (`IEmailSender` / `IDiscordNotifier`), the provider client under `Infrastructure/ExternalApis/{Provider}/`, config + secret per §3.

---

## 6. Testing

- Handlers that use the integration are unit-tested against the **mocked interface** — that is the whole point of the seam ([testing.md](testing.md)). NEVER hit the real vendor in a unit test.
- The concrete client (HTTP parsing, SDK mapping) is integration-tested (deferred) or exercised via a manual smoke test; keep vendor calls out of the unit suite.

---

## 7. Reviewer quick-reject list

- Vendor SDK / `HttpClient` / endpoint string referenced from `Application`, `Domain`, or a controller.
- `new HttpClient()` anywhere; a client not registered via `AddHttpClient`/`AddSingleton` against its interface.
- Secret read outside the constructor, logged, hardcoded, or committed (check `appsettings.json`, not just `.Development.json`).
- An outbound send performed inline on the request path instead of via the Worker.
- A sender with no idempotency key / that can double-send on retry.
- A non-critical external call that can 500 the request (missing fail-soft), or an unbounded timeout.
- Inbound webhook trusted without signature verification + event-id dedupe.

---

## Commit hygiene

Single-line messages: `Feature add - wire transactional email sender`, `Refactor - ...`, `Docs - ...`. NEVER add a Claude signature or `Co-Authored-By` line. See [feature-workflow.md](feature-workflow.md).
