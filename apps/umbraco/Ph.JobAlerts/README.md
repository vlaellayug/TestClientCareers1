# Ph.JobAlerts

This is an *optional* project for including Job Alerts functionality within the careers site.

## Overview

The system has the option to include a Job Alerts feature. This allows a candidate to sign-up for email alerts when matching jobs are added to the site. The basic flow is this:

* Candidate performs a normal job search on the Careers site
* A CTA will be shown in the results that asks if the candidate would like to get email alerts for their search
* If they click 'Create Alert' then a modal window prompts them for their email address
* Upon submission a partial record is created for the candidate that stores their email address, search query and current language (for multilingual sites). An email is then sent to the email address for them to confirm the email belongs to them and that they wish to receive alerts.
* Upon confirmation the subscription record is marked as "Active"
* An external HTTP call triggers the daily **alert cycle** that fetches all active subscriptions, runs each saved search against Azure AI Search / GTS, and looks for jobs added in the lookback window (`DaysBack`, default 1 day)
* Each match is queued as a pending send in the `JobAlertPendingSend` table; a parallel drain phase then sends the emails via `IMailService`
* The email contains an unsubscribe link that lets the candidate unsubscribe in one click
* The subscription record is updated with `LastSendDate` and outcome counters
* A maintenance pass removes inactive and expired subscriptions and purges old completed / dead queue rows
* If the system encounters SMTP issues sending to a subscribed email address multiple consecutive times the account is deactivated and then removed

## Feature Config

Job alerts must be enabled as a feature for subscribers to be able to sign-up and for the dashboard to be visible to non-admins:
```json
"Features": {
    "JobAlerts": true
}
```

## Production Model

The production setup is intentionally split into two jobs:

* **External daily trigger** calls the protected HTTP endpoint and runs the full alert cycle. This is the only production path that should query Azure AI Search / GTS and enqueue that day's subscriber emails.
* **Internal Umbraco scheduler** runs hourly in `MaintenanceOnly` mode. It does not query the search index or enqueue new alerts; it only recovers stale `InFlight` queue rows, drains due pending/retry rows, purges old `Sent` / `Dead` rows, and runs subscription cleanup.

This keeps subscriber email frequency to once per day per subscription via the `(SubscriptionId, BucketDate)` queue constraint, while avoiding hourly search-index load. If the external daily trigger fails or the app restarts during sending, the internal scheduler can still mop up existing queue work afterward.

The relevant production config is:

```json
"JobAlerts": {
  "SchedulerEnabled": true,
  "SchedulerMode": "MaintenanceOnly",
  "RecipientAllowlist": null
}
```

Staging / UAT uses the same scheduler mode if enabled, but keeps the recipient allowlist:

```json
"JobAlerts": {
  "SchedulerEnabled": false,
  "SchedulerMode": "MaintenanceOnly",
  "RecipientAllowlist": [ "*@happydance.love" ]
}
```

## Architecture

The full cycle is a five-step pipeline orchestrated by `IJobAlertCycleService`:

```
                   ┌─────────────────────────────────────────────────┐
   Recurring       │  JobAlertSendingBackgroundService               │
   schedule    ───▶│  (IRecurringBackgroundJob, every                │
   (Umbraco)       │   PollingInterval — default 1h)                 │
                   └────────────┬────────────────────────────────────┘
   HTTP trigger ────────────────┤
   (manual, w/ key)             │
                                ▼
                   ┌─────────────────────────────────────────────────┐
                   │  IJobAlertCycleService.RunCycleAsync            │
                   │                                                 │
                   │  1. Acquire sp_getapplock("Ph.JobAlerts.Cycle") │
                   │     → bail if another instance is running       │
                   │                                                 │
                   │  2. ENQUEUE   AlertCreationService              │
                   │     – run search per active subscription        │
                   │     – serialize matches into                    │
                   │       JobAlertPendingSend (idempotent on        │
                   │       SubscriptionId + BucketDate)              │
                   │                                                 │
                   │  3. DRAIN     EmailAlertSendingService          │
                   │     – recover stale InFlight rows               │
                   │     – claim batches of pending rows             │
                   │     – clean worker tasks up to                  │
                   │       MaxDegreeOfParallelism                    │
                   │     – classify failures via FailureClassifier   │
                   │     – exponential backoff with jitter           │
                   │                                                 │
                   │  4. MAINTAIN  MaintenanceService                │
                   │     – remove inactive/expired subscriptions     │
                   │     – purge Sent / Dead rows past retention     │
                   │                                                 │
                   │  5. WRITE JobAlertRun with run stats            │
                   └─────────────────────────────────────────────────┘
```

When the recurring scheduler is configured with `SchedulerMode = MaintenanceOnly`, it calls `RunMaintenanceOnlyAsync` instead. That path still takes the same SQL app lock, writes a `JobAlertRun` row, drains existing queue work, and runs maintenance, but it skips the enqueue/search phase entirely. Manual dashboard sends and the external HTTP trigger always call `RunCycleAsync` and therefore run the full generation path.

### Data model

Three tables, all created via `MigrationBase` on startup:

| Table | Purpose |
|-------|---------|
| `JobAlert` | One row per subscription. Email, search query, culture, active flag, lifetime counters, failure count. |
| `JobAlertRun` | One row per cycle execution. Start/Send/Finish timestamps, totals, run message. |
| `JobAlertPendingSend` | Durable queue. One row per "alert to send" for a given subscription on a given `BucketDate` (today's UTC date). Status: Pending → InFlight → Sent / Failed / Dead. Includes serialized payload so retries don't re-query the search index. |

### Idempotency

Two guarantees keep the system safe under retries and concurrent triggers:

* **Unique index** on `JobAlertPendingSend(SubscriptionId, BucketDate)` plus `INSERT ... WHERE NOT EXISTS` on enqueue. Re-running the cycle on the same day silently no-ops on already-queued subscribers.
* **Distributed lock** via SQL Server's `sp_getapplock` with `@LockOwner='Session'`. Two web instances (or an admin manually hitting the HTTP endpoint while the recurring job fires) won't both run a cycle — the second caller logs *"Cycle skipped — another instance is already running"* and returns.

### Retry / backoff

`FailureClassifier` maps exceptions to `SendOutcomeKind`:

| Exception | Classification |
|-----------|---------------|
| `SmtpException` with `MailboxBusy`, `TransactionFailed`, `ServiceNotAvailable`, etc. | Transient |
| `SmtpException` with permanent 5.x.x rejects | Permanent |
| `FormatException` (bad address) | Permanent |
| Subscription not found / inactive at drain time | Permanent |
| `TaskCanceledException`, `SocketException`, `HttpRequestException` | Transient |
| `RequestFailedException` (Azure Search) with 4xx hints in message | Permanent |
| Anything else | Transient (`MaxAttempts` is the safety net) |

Transient failures schedule the row for retry with **exponential backoff + jitter**: `NextAttemptAt = UtcNow + BaseBackoff × 2^(AttemptCount−1) + jitter(0–30s)`. After `MaxAttempts` (default 5) the row becomes `Dead` and the subscription's `FailedCount` is incremented atomically. The existing `MaxFailuresBeforeDisabling` threshold (default 7) still drives deactivation — but it's now driven by *exhausted retries*, not first failures, so a 5-minute SMTP outage no longer carpet-deactivates the subscriber base.

### Bounded parallel drain (de-queuing)

The drain phase processes the queue with **bounded parallelism**: clean worker tasks capped by `MaxDegreeOfParallelism` (default 4), drawn from claimed batches of up to `BatchSize` (default 100) rows at a time. The loop runs until `ClaimBatchAsync` returns zero due rows.

Why bounded and not unbounded? Unbounded would saturate the SMTP provider, exhaust the SQL connection pool, and trip rate limits. Sequential (the old design) is too slow at 2k+ subscribers — a single sequential cycle of 5,000 subscribers at ~300 ms per send is ~25 minutes; at 4-way parallel it's ~6.

A few subtle things in the implementation worth knowing about:

* **Atomic-ish claim in one scope.** `ClaimBatchAsync` selects due ids with `UPDLOCK`, flips those rows from `Pending` to `InFlight`, increments `AttemptCount`, then fetches the claimed rows in the same Umbraco scope. Two parallel drainers (different web instances) can't both grab the same row.
* **Per-iteration scopes.** Each worker opens its own NPoco `IScope` via the repository — scopes aren't thread-safe, so we never share one across worker tasks.
* **Atomic subscription updates.** Subscription stats (`EmailsSent`, `FailedCount`, `Active`, `LastSendDate`) are written via a single conditional `UPDATE` in `IStorageService.RecordSendOutcomeAsync`. The old read-modify-write pattern would race under parallel sends.
* **Terminal-only stats.** Subscription counters only move on *terminal* outcomes (Success, Permanent, or final transient failure after `MaxAttempts`). A transient retry mid-cycle doesn't bump `FailedCount`.
* **Stuck-row recovery.** Rows that have been `InFlight` longer than `InFlightTimeout` (default 30 minutes) are returned to `Pending` before the next claim. Covers a worker or process that crashed after claiming a row but before recording the outcome.
* **Throttle scope.** The 500 ms `CreationDelayPeriod` still applies during the enqueue phase (where Azure Search calls happen). It does *not* apply during drain — SMTP rate-limiting is handled by the classifier + backoff.

### Queue retention

`JobAlertPendingSend` is a durable work queue and short-term diagnostic log, not a permanent audit table. The maintenance phase trims it on every successful cycle:

| Status | Retention | Config |
|--------|-----------|--------|
| `Sent` | 7 days | `SentRetentionDays` |
| `Dead` | 30 days | `DeadRetentionDays` |

`Pending` rows stay until they are sent or exhaust retries. `InFlight` rows are recovered after `InFlightTimeout` and then follow the normal retry path.

### Observability

Each cycle gets a `Guid` correlation id pushed into Serilog's `LogContext`, so every downstream log entry from that run carries `JobAlertRunId={guid}`. Worker tasks suppress the parent execution context to avoid sharing Umbraco / NPoco ambient scopes, then re-push the correlation id explicitly.

The `JobAlertRun` row's `Message` column captures aggregate counters at the end of the cycle: `Enqueued`, `Sent`, `Retried`, `Dead`, `RecoveredInFlight`, `Purged`, `DeadPurged`, `InactiveDeleted`, `ExpiredDeleted`.

## Cadence: how often do subscribers actually get email?

**At most one email per subscriber per UTC day, regardless of how often the scheduler ticks.**

This is the same behaviour as the old daily HTTP-triggered design — but it's worth understanding *why*, because the new `PollingInterval` knob looks like it controls send frequency and it doesn't.

Two mechanisms enforce the daily cap:

1. **`BucketDate` idempotency.** The enqueue phase keys every pending send on `(SubscriptionId, BucketDate)` where `BucketDate = DateTime.UtcNow.Date`. There's a unique index on that pair. A second enqueue for the same subscriber on the same UTC date is a silent no-op.
2. **`DaysBack` lookback.** Each search runs with `CreatedWithin = TimeSpan.FromDays(DaysBack)`. The default of 1 means only jobs added in the last 24 hours appear.

So `PollingInterval` governs **how often the scheduler wakes up and *checks*** — not how often emails are sent. Most ticks do almost no work.

### Worked example (`PollingInterval=01:00:00`, `DaysBack=1`)

| Time (UTC) | What happens |
|---|---|
| **00:00** | First tick of the day. Enqueue inserts a `JobAlertPendingSend` row for each active subscription whose search returns new jobs. Drain sends them. This is "the run" for the day. |
| **01:00** | Tick. Enqueue: every subscription already has today's bucket → 0 new rows inserted. Drain: 0 due rows. Maintenance + purge run, cycle exits in seconds. |
| **02:00–23:00** | Same as 01:00 — no-op ticks that just run maintenance and confirm there's nothing to do. |
| **Next 00:00** | UTC date flips, `BucketDate` is now the new day, enqueue inserts fresh pending rows. |

Each subscriber received exactly one email that day.

### What `PollingInterval` actually controls

Three things, all about *responsiveness*, not frequency:

1. **Retry latency.** A row that fails transiently and is scheduled to retry in 2 minutes won't actually be retried until the next tick. With `PollingInterval=01:00:00` (default), worst-case retry latency is ~1 hour. Acceptable for this workload.
2. **How early "today's batch" starts after UTC midnight.** If the previous tick was at 23:30 and `PollingInterval=01:00:00`, today's batch starts at 00:30 — half an hour into the new day.
3. **Stuck-row recovery visibility.** Rows that have been `InFlight` longer than `InFlightTimeout` are reclaimed by the next drain. `PollingInterval` still affects how soon that drain runs, but the abandonment threshold itself is configured separately.

### What's *not* currently supported

The `BucketDate` is a `date`, not a datetime. So:

* **Twice-daily digests** (morning + evening) would need either a `BucketHour` extension to the idempotency key, or a separate "delivery slot" enum.
* **Weekly cadence** would need `BucketDate` to be week-aligned (or `BucketWeek`) plus a `DaysBack=7` lookback. The plumbing isn't there.
* **Per-subscriber cadence** ("Joe wants weekly, Jane wants daily") similarly needs the bucket key to incorporate the subscriber's preference.

These are deliberately out of scope — the goal of this design was robustness for the existing daily flow, not new cadences. The current shape leaves the door open: extending the idempotency key is the only schema change needed.

## Base URL resolution

Email links need an absolute URL. The HTTP-triggered path takes it from the incoming request; the recurring background job has no request context, so the resolver tries four sources in order:

1. **`PhCreative:JobAlerts:SiteBaseUrl`** if set — JobAlerts-specific override. Set this when you want the alert emails to point at a *different* URL from the rest of the site (e.g. on staging, to make email links point at the production hostname). Unparseable values fall through rather than blocking the chain.
2. **`Umbraco:CMS:WebRouting:UmbracoApplicationUrl`** — Umbraco's own canonical "what's the public URL of this site" setting. The same value other Umbraco features (webhooks, scheduled tasks, notifications) consult, so it's typically already set in `appsettings.Production.json` / `appsettings.Staging.json`. This is the right place to set the URL for most environments.
3. **The first Umbraco domain** assigned to the home page node (Umbraco → Settings → Domains and Languages). Wildcard domains are deprioritized; bare hostnames are upgraded to HTTPS; relative paths and `#` sentinels are skipped.
4. **The home page's `UrlMode.Absolute` URL** — last resort. In dev this often returns `http://localhost:port` which is fine locally but wrong for production emails.

If all four fail, the cycle logs an error and aborts without writing a `JobAlertRun` row. The recurring service also logs the resolved URL once at startup so misconfiguration is visible at boot rather than only after a cycle fails:

```
Job Alerts: scheduler will use base URL https://www.example.com/ for email links.
```

Or, if nothing was resolvable:

```
Job Alerts: SchedulerEnabled=true but no base URL could be resolved. The cycle will abort each tick until either PhCreative:JobAlerts:SiteBaseUrl is set, Umbraco:CMS:WebRouting:UmbracoApplicationUrl is set, or an Umbraco domain is assigned to the home page.
```

**For most sites this means no extra JobAlerts config is needed** — `UmbracoApplicationUrl` is typically already set in `appsettings.Production.json` / `appsettings.Staging.json` for other Umbraco features, and the resolver picks it up automatically. `SiteBaseUrl` is a deliberate per-feature override, not a required setting.

## Configuration

In `appSettings.json` you'll need to ensure that within the `Features` section that `JobAlerts` is `true` and the project configured.

```json
 "PhCreative": {
    "Features": {
      "JobAlerts": true
    }
```

### What `Features:JobAlerts` actually controls

The flag is the site-level kill-switch for the whole feature. When `false`:

* The **recurring background scheduler** exits immediately on each tick — no enqueues, no sends, no SQL noise beyond a single debug-level log line.
* The **sign-up endpoints** all return `404` so stale front-end forms can't quietly create subscriber rows in a database that has no plan to email them. Covers all three entry points:
  * `POST /JobAlertsApi/SignUp` (Surface controller — internal-only)
  * `POST /umbraco/api/v1/jobalert/signup` (Content API)
  * `POST /umbraco/api/v1/jobalert/subscribe` (Content API — verification/resubscribe)
  * The subscribe **page** (`/subscribe?id=…&email=…` rendered via `JobAlertSubscribeController`) also returns 404.
* The **back-office content tree** hides any `jobAlert*`-aliased content types, so editors don't see the configuration node.
* The **dashboard** is denied to non-admin editors/writers via Umbraco access rules.

When `false`, what *still* works:

* The **HTTP send-trigger** (`/Umbraco/Surface/JobAlertSending/SendAlerts`) — still functional but guarded by `SendRunKey`; harmless if you don't hit it. (If you want belt-and-braces hard-off, set `SchedulerEnabled` false too and rotate the key.)
* The **unsubscribe** endpoints (both the Content API `POST /umbraco/api/v1/jobalert/unsubscribe` and the Surface render controller for unsubscribe pages) — operators must be able to honour unsubscribe requests even on a feature-off site (GDPR / list hygiene).
* The **database migrations** — the tables stay maintained so re-enabling the feature later is a config flip, not a redeploy.
* The **dashboard API** — for admins, so historical run stats stay queryable.

For most sites this means: leave `Features:JobAlerts=false` (the default) and nothing about job alerts ever runs.

### Per-environment settings

The repository ships with safe defaults split across `appsettings.json` and the environment-specific files. **The recurring scheduler is OFF by default in the base config and only enabled by `appsettings.Production.json`.** This is deliberate — accidentally inheriting an "on" default in a non-Production environment could send real emails from a test database.

| Setting | `appsettings.json` (base) | Development | Staging | Production |
|---|---|---|---|---|
| `SchedulerEnabled` | `false` | `false` | `false` | `true` |
| `RecipientAllowlist` | `null` | `[ "*@happydance.love" ]` | `[ "*@happydance.love" ]` | `null` |

#### Reasoning:

* **Base file** is conservative — anything that doesn't *explicitly* opt in to a different value gets safe behaviour.
* **Development and Staging** keep the scheduler off so cycles only run when an operator explicitly triggers them via the dashboard's "Send Job Alerts" button or the HTTP endpoint. The allowlist is configured as a belt-and-braces guard: even if the scheduler gets flipped on by mistake, only `@happydance.love` addresses can receive email.
* **Production** turns the scheduler on and removes the allowlist so real subscribers get their alerts.

A startup safety assertion enforces this: `JobAlertSendingBackgroundService` checks at construction time that **if** `SchedulerEnabled=true` **and** the environment is not `Production`, **then** `RecipientAllowlist` must be non-empty. If that rule is violated, the scheduler logs a critical-level message explaining what's wrong and refuses to run any ticks. The rest of the app continues to start normally — only the scheduler is disabled. The HTTP trigger still works (it has its own `SendRunKey` guard).

To temporarily exercise the recurring path locally, override in `appsettings.Local.json` (not committed):

```json
{
  "PhCreative": {
    "JobAlerts": {
      "SchedulerEnabled": true,
      "PollingInterval": "00:01:00",
      "RecipientAllowlist": [ "*@happydance.love" ]
    }
  }
}
```

### All JobAlerts settings

You can override any of the defaults defined in `JobAlertConfig` by adding to the `JobAlerts` section under `PhCreative`:

```json
 "PhCreative": {
    "JobAlerts": {
      "DaysBack": 1,
      "MaxFailuresBeforeDisabling": 7,
      "MaxNewJobsToFetch": 50,
      "DeleteInactiveAfterDays": 2,
      "ExpiryMonths": 12,
      "IncludeCulture": false,
      "SendRunKey": "ddacc87b-7261-4f93-ba2c-596fb4d3ee47",
      "CreationDelayPeriod": "00:00:00.500",

      "PollingInterval": "01:00:00",
      "SchedulerEnabled": true,
      "SiteBaseUrl": null,

      "MaxDegreeOfParallelism": 4,
      "BatchSize": 100,
      "MaxAttempts": 5,
      "BaseBackoff": "00:02:00",
      "InFlightTimeout": "00:30:00",
      "LockTimeoutSeconds": 5,
      "SentRetentionDays": 7,
      "DeadRetentionDays": 30,

      "RecipientAllowlist": null
    }
```

### Key knobs

| Setting | Default | Purpose |
|---------|---------|---------|
| `PollingInterval` | `01:00:00` | How often `JobAlertSendingBackgroundService` ticks. **Does not control how often subscribers receive email** — that's capped at once per UTC day by the `BucketDate` idempotency key. See the [Cadence](#cadence-how-often-do-subscribers-actually-get-email) section. Controls retry latency, stuck-row recovery time, and how quickly the day's batch starts after UTC midnight. |
| `SchedulerEnabled` | `true` | When `false`, the recurring job is a no-op and cycles only run via the HTTP trigger. |
| `SiteBaseUrl` | *(none)* | Optional JobAlerts-specific base URL override. When unset, the resolver falls back to **(1)** `Umbraco:CMS:WebRouting:UmbracoApplicationUrl`, then **(2)** the first Umbraco domain assigned to the home page, then **(3)** the home page's `UrlMode.Absolute` URL. See [Base URL resolution](#base-url-resolution). The HTTP trigger continues to use `Request.GetBaseUri()` so this is unused for manual runs. |
| `MaxDegreeOfParallelism` | `4` | Concurrent SMTP sends in the drain phase. Tune to your SMTP provider's per-connection limits. |
| `BatchSize` | `100` | Rows claimed per drain iteration. Bigger = fewer claim round trips, larger transactions. |
| `MaxAttempts` | `5` | Transient retries before a row goes to `Dead`. |
| `BaseBackoff` | `00:02:00` | Backoff base; effective delay is `BaseBackoff × 2^(AttemptCount−1) + jitter`. With defaults: ~2 / 4 / 8 / 16 / 32 min. |
| `InFlightTimeout` | `00:30:00` | How long a claimed queue row may remain `InFlight` before the next drain treats it as abandoned and returns it to `Pending`. |
| `LockTimeoutSeconds` | `5` | How long to wait for `sp_getapplock` before skipping the run. |
| `SentRetentionDays` | `7` | How many days to keep successful `Sent` queue rows for diagnostics before purging. |
| `DeadRetentionDays` | `30` | How many days to keep `Dead` queue rows for operator triage before purging. |
| `CreationDelayPeriod` | `00:00:00.500` | Per-subscription delay during the *enqueue* phase to be kind to Azure Search. Does not apply to drain. |
| `SendRunKey` | *(required)* | Secret key for the HTTP trigger. |
| `RecipientAllowlist` | *(none)* | **Staging-only safety net.** When non-empty, only subscribers whose email matches one of the configured patterns receive emails — all others are short-circuited to `Dead` (visible on the dashboard). Patterns support a leading `*` wildcard for domain matching (`*@happydance.love`) or exact addresses. Leave null/empty in production. See [Testing the cycle safely](#testing-the-cycle-safely). |

### Triggering manually

The HTTP endpoint is still available as a manual lever (e.g. for DR, or for ops to force a re-run):

```
GET /Umbraco/Surface/JobAlertSending/SendAlerts?key={SendRunKey}&days={optional override}
```

If a cycle is already running, the call acquires no work and logs the skip — it does not error.

### Umbraco Configuration

In Umbraco you will need to ensure the `Job Alert Settings` node is created underneath the main `Site Settings` node.

You will also need to have created a `Subscribe` and `Unsubscribe` page beneath the Jobs section.

## Testing the cycle safely

Unit tests in `Ph.JobAlerts.Tests` cover the C# logic (classifier, backoff, cycle phase ordering, send-path outcomes). They don't cover everything though — `sp_getapplock`, the migrations, the unique index, real Umbraco template rendering, real SMTP behaviour, and real Azure Search throttling all live outside the C# layer. Here's how to build confidence end-to-end without spamming real subscribers.

### Local smoke test with a fake SMTP server

The single most useful tool for this is [PaperCut](https://github.com/ChangemakerStudios/Papercut-SMTP) or [smtp4dev](https://github.com/rnwood/smtp4dev) — a fake SMTP server with a web UI that captures every email and shows you the rendered HTML, headers, and attachments.

See our [Testing sending emails docs](https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/231014401/Testing+Sending+Emails).

Then in `appsettings.Local.json`:

```json
{
  "Umbraco": {
    "CMS": {
      "Global": {
        "Smtp": {
          "Host": "localhost",
          "Port": 25,
          "From": "test@example.com"
        }
      }
    }
  },
  "PhCreative": {
    "JobAlerts": {
      "SchedulerEnabled": true,
      "PollingInterval": "00:01:00",  // tight feedback loop
      "SiteBaseUrl": "https://localhost:44339",
      "MaxDegreeOfParallelism": 2,
      "BatchSize": 10,
      "BaseBackoff": "00:00:10",      // 10s so retries are observable in one sitting
      "MaxAttempts": 3,
      "DaysBack": 30,                 // wider window for older seed data
      "InFlightTimeout": "00:05:00",
      "SendRunKey": "local-test-key"
    }
  }
}
```

What to verify by hand:

* One tick fires → rows appear in `JobAlertPendingSend` → emails appear in smtp4dev.
* A second tick (a minute later) is a no-op — no new rows, no new emails. (The `BucketDate` index is doing its job.)
* Hit the HTTP trigger while the recurring job is mid-cycle (`/Umbraco/Surface/JobAlertSending/SendAlerts?key=local-test-key`). Logs should show `Cycle skipped — another instance is already running`.
* Stop the app mid-drain (Ctrl+C), restart. `InFlight` rows older than `InFlightTimeout` should be reclaimed on the next tick.
* To exercise retries: point the SMTP port at `2526` (wrong) for a minute. Watch `AttemptCount` increment and `NextAttemptAt` push out exponentially. Switch back to `2525`. Watch them succeed on the next due tick.

This rung catches almost every realistic bug in the new code. ~30 minutes one-time setup, then minutes per test cycle.

**Diagnostic queries:** see [`smoke-checks.sql`](smoke-checks.sql) for a grouped set of SQL snippets covering pre-flight (do I have data?), schema sanity (did the migration run?), latest run summary, queue state breakdown, drill-down by `CorrelationId`, stuck-row detection, "what would have been emailed" accounting, and dev-only reset commands.

### Staging with the recipient allowlist

For testing against real SMTP infrastructure, real Umbraco templates, and real Azure Search — but without sending to actual subscribers — set `RecipientAllowlist` to addresses you control:

```json
"PhCreative": {
  "JobAlerts": {
    "SchedulerEnabled": true,
    "RecipientAllowlist": [ "*@happydance.love", "*@yourcompany.com" ]
  }
}
```

With this set, the cycle runs normally — searching, enqueueing, draining — but `EmailAlertSendingService.SendOneAsync` short-circuits any address that doesn't match the patterns. Skipped rows are marked `Dead` (not retried), and a log entry is written for each:

```
Job Alerts: Skipping alice@example.com (subscription 1234…) — not on RecipientAllowlist.
```

The dashboard counts on the `JobAlertRun` row tell you exactly how many *would* have been emailed had the allowlist been off. Section 7 of [`smoke-checks.sql`](smoke-checks.sql) bundles a labelled query for this — output looks like:

```
Outcome                          Count
-------------------------------- -----
Sent (allowlisted)                   3
Skipped (allowlist)                547
Skipped (inactive)                   2
```

**To do a final production dry-run before flipping the switch:** set `RecipientAllowlist` to *only your own email*, deploy, let one cycle run, confirm you got the expected email. Then unset the allowlist (or set it to `null`/empty) and let the next cycle run for real.

The guard is a no-op when the array is null or empty — leave it that way in production.

### What's deliberately not tested in C#

`PendingSendRepository` and `SqlAppLock` rely on SQL Server contracts (unique index enforcement, `UPDLOCK`/`READPAST` claim semantics, session-scoped lock semantics) that can't be exercised against a mock without giving false confidence. If/when CI gains a SQL Server runner, these are the obvious candidates for integration tests.

## Tests

Tests go into `Ph.JobAlerts.Tests`.

## SQL Server only

The application lock is implemented with `sp_getapplock` / `sp_releaseapplock`, which are SQL Server specific. The codebase is SQL-Server-only already (Umbraco + NPoco `SqlServerSyntax`), so this isn't a new constraint — but worth flagging for anyone considering porting the backend to a different provider.

## Further Info

Check out the [JobAlerts Documentation](https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/99647491/Job+Alerts) in Confluence.
