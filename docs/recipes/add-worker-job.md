# Recipe: Add a new Worker job

> Read first: `src/MarketPal.Worker/CLAUDE.md`

## Steps

### 1. Add a case to `JobRunner.RunJobAsync`

`src/MarketPal.Worker/JobRunner.cs`

```csharp
case "import-foo":
    await SendInNewScope<ImportFooCommand>(scopeFactory, new(), ct);
    break;
```

If the command needs computed parameters (e.g., date ranges), build them inline:

```csharp
case "import-earnings-calendar":
    var today = DateOnly.FromDateTime(now);
    await SendInNewScope<ImportEarningsCalendarCommand>(
        scopeFactory,
        new(today.AddMonths(-1), today.AddMonths(6)),
        ct);
    break;
```

**Always use `SendInNewScope`** — see `Worker/CLAUDE.md` for why.

### 2. Build & push the worker image

Local build + push (for first deploy of a new job):

```bash
# from repo root
gcloud builds submit --config cloudbuild.worker.yaml
```

The Cloud Build worker trigger does this automatically on push to `main`. For ad-hoc pushes you can submit manually.

### 3. Create the Cloud Run Job in GCP Console

`Cloud Run → Jobs → Create Job`:
- **Container image**: `us-central1-docker.pkg.dev/marketpal-dev/marketpal-api-worker/worker:latest`
- **Job name**: `import-foo` (matches the JobRunner case)
- **Region**: `us-central1`
- **Container arguments**: `--Job=import-foo` (one argument with `=`, not space-separated)
- **Memory**: 512 MiB for lightweight jobs, 1 GiB for bulk imports
- **Max retries**: 1
- **Task timeout**: 10–20 minutes depending on workload
- **Variables & Secrets → Secrets**: reference `db-connection`, `fmp-api-key`, etc. as needed
- **Connections**: add Cloud SQL instance `marketpal-dev:us-central1:marketpal-db`

### 4. Test manually

On the new job page → **Execute** → wait for "Succeeded" → check logs.

Common first-run failures:
- "no job name specified" → fix the container argument to use `=` syntax (`--Job=import-foo`).
- DB connection failures → secrets not bound; double-check the Secrets section.
- OOM → see `Worker/CLAUDE.md` for the streaming/scoping checklist.

### 5. Schedule with Cloud Scheduler

`Cloud Scheduler → Create Job`:
- **Name**: `trigger-import-foo`
- **Region**: `us-central1`
- **Frequency** (cron): pick the right cadence (e.g., `0 3 * * *` for daily 3am UTC)
- **Timezone**: UTC
- **Target type**: HTTP
- **URL**: `https://us-central1-run.googleapis.com/apis/run.googleapis.com/v1/namespaces/marketpal-dev/jobs/import-foo:run`
- **HTTP method**: POST
- **Auth**: Add OIDC token
  - Service account: `cloud-scheduler-invoker@marketpal-dev.iam.gserviceaccount.com`
  - Audience: `https://us-central1-run.googleapis.com/`

### 6. Verify IAM (first-time only)

If this is the first time the scheduler invokes a Cloud Run Job:
```bash
gcloud run jobs add-iam-policy-binding import-foo \
  --region=us-central1 \
  --member="serviceAccount:cloud-scheduler-invoker@marketpal-dev.iam.gserviceaccount.com" \
  --role="roles/run.invoker"
```

### 7. After future code changes

Cloud Run Jobs cache the image digest from the time you created/updated the job. After pushing a new image:

```bash
gcloud run jobs update import-foo \
  --image us-central1-docker.pkg.dev/marketpal-dev/marketpal-api-worker/worker:latest \
  --region us-central1
```

Or click **Edit & Save** in the Console (it re-resolves the `:latest` tag without changing anything else).

## Optional: alerting

The Worker emits exit code 1 on failures, which the Cloud Monitoring log-based alert picks up and routes through Pub/Sub → Cloud Function → Discord. No extra wiring needed — just don't swallow exceptions in your handler.

## Update documentation

If your job introduces a new pattern (e.g., a different scope strategy, new resource sizing), update `Worker/CLAUDE.md`.
