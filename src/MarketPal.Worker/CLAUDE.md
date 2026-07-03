# Worker (Cloud Run Jobs)

Single-process job runner. One container, one job per execution, exits when done. Triggered by Cloud Scheduler → Cloud Run Jobs.

## How it works

1. Container starts, reads the `Job` configuration value (`--Job=<name>` argument or `Job` env var).
2. `JobRunner` (a `BackgroundService`) matches the name in a `switch`, runs the corresponding MediatR command(s), then signals the host to exit.
3. Cloud Run Job execution reports success (exit code 0) or failure (exit code 1) — Cloud Monitoring picks up failures and pages Discord (see deployment notes).

## JobRunner pattern

```csharp
private async Task RunJobAsync(string jobName, CancellationToken ct)
{
    var now = DateTime.UtcNow;

    switch (jobName)
    {
        case "import-stock-quotes":
            await SendInNewScope<ImportBulkStockQuotesCommand>(scopeFactory, new(), ct);
            break;

        case "import-financials-current-year":
            await ImportFinancialsForYear(scopeFactory, now.Year, ct);
            break;

        case "import-earnings-calendar":
            var today = DateOnly.FromDateTime(now);
            await SendInNewScope<ImportEarningsCalendarCommand>(
                scopeFactory,
                new(today.AddMonths(-1), today.AddMonths(6)),
                ct);
            break;

        default:
            throw new ArgumentException($"Unknown job: {jobName}");
    }
}
```

## Scope-per-handler — non-negotiable

**Every** MediatR command sent from the JobRunner MUST go through `SendInNewScope<TRequest>(...)`. This creates a fresh DI scope per command, which means a fresh `DbContext`. Without this, all change-tracker entities accumulate in the same DbContext for the entire job, OOMing the container after a few hundred records.

```csharp
private static async Task SendInNewScope<TRequest>(IServiceScopeFactory scopeFactory, TRequest request, CancellationToken ct)
    where TRequest : IRequest
{
    using var scope = scopeFactory.CreateScope();
    var sender = scope.ServiceProvider.GetRequiredService<ISender>();
    await sender.Send(request, ct);
}
```

When a job calls multiple commands in a loop (e.g., `ImportFinancialsForYear` runs all 5 periods × 3 statements = 15 commands), each one gets its own scope.

For commands that return a result (e.g. `CheckNewFilingsCommand` → `CheckNewFilingsResult`), use the two-generic overload `SendInNewScope<TRequest, TResponse>(...)` — the job discards the result (the handler logs its own summary), but the constraint `IRequest<TResponse>` needs the second type parameter.

## Adding a new job

See `docs/recipes/add-worker-job.md`. Quick checklist:

1. Add a `case "..."` to the JobRunner switch.
2. Resolve the right command + parameters there (often computing dates from `DateTime.UtcNow`).
3. Use `SendInNewScope<TCommand>(...)` to dispatch.
4. Build & push the worker image.
5. Create the Cloud Run Job in GCP Console with `--Job=<name>` argument.
6. Schedule with Cloud Scheduler (HTTP trigger, OIDC auth).
7. Test manual run before scheduling.

## Resource sizing

| Job type | Memory | Why |
|---|---|---|
| Lightweight per-stock imports (insider, news, earnings calendar) | 512 MiB | Small CSV / paged JSON |
| Bulk financial statements | 1–2 GiB | Large CSV, lots of entities — stays at ~600 MiB with the streaming + scope-per-handler patterns |
| Profile / quote bulk imports | 1 GiB | Many parts, but each is small |

If a new job OOMs, first verify it's using:
- Streaming for FMP CSV (not `GetStringAsync`)
- `SendInNewScope` for command dispatch
- `ClearChangeTracker()` after batch saves (in the handler, see `Persistence/CLAUDE.md`)

## Gotchas

### Cloud Run Jobs cache the image digest
After pushing a new worker image, **executing an existing job uses the OLD digest**. Either update the job to repoint at `:latest` (via `gcloud run jobs update --image ...:latest`) or click "Edit & Save" in the Console (which re-resolves the tag).

### Argument vs env var for job name
Cloud Run Jobs lets you pass `--Job=<name>` as a container argument. ASP.NET binds this to the `Job` configuration key automatically. Don't try to use `--Job <name>` (space-separated) — Cloud Run treats it as two arguments and you'll get "no job name specified".

### One container, one job
The Worker is **not** designed to run multiple jobs in one container. Each Cloud Run Job has its own service definition with one job name baked into its arguments. Don't try to multiplex.

### Migrations on startup
Worker doesn't apply migrations on startup (only the API does). If you create a migration, the API must redeploy first so the schema is updated before the Worker tries to touch the new tables.

### Errors → exit code 1 → Cloud Monitoring alert
The catch block in `ExecuteAsync` sets `Environment.ExitCode = 1` on failure. Cloud Monitoring has a log-based alert that fires on this, which routes through Pub/Sub → Cloud Function → Discord. Don't swallow exceptions in handlers; let them bubble up so the alert fires.
