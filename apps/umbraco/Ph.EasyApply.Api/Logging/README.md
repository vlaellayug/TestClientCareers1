# ATS Application Logging

This module adds **PI-safe operational logging** for ATS job applications and provides **monthly aggregation + retention purge** to avoid long-term database bloat. It is not designed to store detailed application data or be a source of truth for individual applications, but rather to capture enough information to monitor and troubleshoot the application submission process.

**Note:** It is only enabled if `Features.ApplicationsFormsEnabled` is `true`.

When application forms are disabled then the logging module is not active and no logs are captured and no logs are visible.

---

## Goals

- Capture enough data to diagnose application submission issues and track success/error rates.
- Understand Candidate issues by correlating multiple attempts into unique user sessions.
- Avoid storing personally identifiable information (PI) in the database.
- Retain only a short window of detailed submission attempts (e.g. 45 days) for immediate troubleshooting.
- Archive historical statistics monthly into compact aggregate tables for long-term trend reporting.

---

## Core Concepts: Attempts vs. Sessions
To accurately report on ATS integration health, this module tracks metrics on two levels:

**Attempts (System Health)**: Every time a user clicks "Submit", a record is created. If a user hits a validation error, fixes it, and submits again, that is two attempts (one error, one success) resulting in a 50% technical success rate.

**Sessions (Candidate Conversion)**: Using a short-lived cookie (`SubmissionGroupId`), we group those attempts together. In the scenario above, the system recognizes one candidate who eventually succeeded, resulting in a 100% human conversion rate.

## Viewing the Logs

The logs are accessible via the Umbraco backoffice in the **Vacancies** section (only when application forms are enabled). The main view shows monthly totals, and you can drill down into error breakdowns and raw attempt records for recent months.

## What Gets Logged

Each submission attempt creates one record in the **raw** log table.

### Raw Log Table: `HdAtsApplicationLog`

| Column | Type | Notes |
|---|---|---|
| `ApplicationId` | string (PK) | Unique ID for this submission attempt |
| `JobId` | string | ATS job ID |
| `JobRef` | string | ATS job reference |
| `LangCode` | string | e.g. `en_US`, `es` |
| `ApplyDate` | datetime | Stored as UTC (set by insert code) |
| `Status` | char(1) | `'S'` = success, `'E'` = error |
| `SubmissionGroupId` | string? | Correlates retries (cookie grouping) |
| `ErrorCode` | string? | Normalized error code (enum name) |
| `ErrorMessage` | string? | **Sanitized** message only (avoid PI) |
| `UpstreamStatus` | int? | HTTP status from ATS/downstream |

### Correlation / Retry Grouping

We group retry attempts using a **server-managed cookie** (same origin), which generates a `SubmissionGroupId` and persists it short-term so subsequent retries are linked without front-end changes.

> Note: cookies are still an online identifier; keep the cookie short-lived, scoped, and used only for retry correlation.

---

## Monthly Aggregation & Retention

To avoid storing raw attempt rows long-term, we archive monthly statistics into two aggregate tables.

### Monthly Totals Table: `HdAtsApplicationLogMonthlyTotals`

One row per month containing headline counts:

| Column | Notes |
|---|---|
| `Year`, `Month` | Unique month key |
| `PeriodStartUtc`, `PeriodEndUtc` | Month window `[start, end)` in UTC |
| `TotalCount` | Total attempts |
| `SuccessCount` | Attempts with `Status='S'` |
| `ErrorCount` | Attempts with `Status='E'` |
| `DistinctGroupCount` | Distinct `SubmissionGroupId` (optional) |
| `DistinctErrorGroupCount` | Distinct `SubmissionGroupId` with at least one error (optional) |
| `LastAggregatedUtc` | When the row was last updated |

Unique index: `(Year, Month)`.

### Monthly Error Breakdown Table: `HdAtsApplicationLogMonthlyErrors`

Multiple rows per month, one per `ErrorCode`:

| Column | Notes |
|---|---|
| `Year`, `Month` | Month key |
| `ErrorCode` | Normalized error code string (e.g. `InvalidRequest`) |
| `Count` | Number of errors with this code |
| `PeriodStartUtc`, `PeriodEndUtc`, `LastAggregatedUtc` | Metadata |

Unique index: `(Year, Month, ErrorCode)`.

---

## Database Migrations

Umbraco migrations run at startup (RuntimeLevel.Run) and create tables if they do not exist:

- `HdAtsApplicationLog`
- `HdAtsApplicationLogMonthlyTotals`
- `HdAtsApplicationLogMonthlyErrors`

### Raw Table Indexes

Indexes are created to support common filters:

- `Status`
- `ApplyDate`
- `(JobId, ApplyDate)`
- `(JobRef, ApplyDate)`
- `(Status, ApplyDate)`

> SQL Server note: indexes are created with ascending sort order; this is sufficient for range scans and most filtering.

---

## Services

### Storage Service (Raw Log)

A storage service provides:

- Insert a single raw attempt record
- Search by `Status`, `JobId`, `JobRef`, and date range
- Aggregate stats (counts, daily buckets, top errors)
- Retention deletion by cutoff date

All DB writes use `IScopeProvider.CreateScope()` with `scope.Complete()`.
Read-only operations use `CreateScope(autoComplete: true)`.

### Maintenance Service (Aggregation + Purge)

`IApplicationLogMaintenanceService` provides:

- `AggregatePreviousMonthAsync()`  
  Aggregates the last *closed* month into the monthly tables (idempotent).
- `AggregateMonthAsync(periodStartUtc, periodEndUtc)`  
  Aggregates a specified closed month window.
- `PurgeWithRetentionAsync(retentionDays)`  
  Deletes raw rows older than `UtcNow - retentionDays`.
- `PurgeRawOlderThanAsync(cutoffUtc)`  
  Deletes raw rows older than a cutoff.

Aggregation is safe to rerun because the monthly tables have unique keys and are updated in place.

---

## Scheduling (RecurringHostedServiceBase)

Maintenance runs via Umbraco’s `RecurringHostedServiceBase`:

- Runs on a configured period (recommended: **daily**)
- Aggregates the **previous month** (idempotent)
- Purges raw rows older than retention (recommended: **45–60 days**)

Daily scheduling is recommended so if the site is down on the 1st/2nd the job still catches up.

---

## Seeding with Test Data

A seeding service is available to generate test data for development/testing purposes. It creates a mix of successful and failed attempts across multiple months to allow testing of aggregation and reporting features. 

*This is only available when running in Development environment*.

To run the service run the app in development and call the following endpoints:

`POST:` `https://localhost:44377/umbraco/api/testlogging/reset` - Deletes all existing log data (raw and monthly aggregates).

`POST:` `https://localhost:44377/umbraco/api/testlogging/generate-full-dataset?monthsBack=12&recordsPerMonth=500` - generates test data over a period.

---

## Configuration

Options are bound using the shared `GetPhSection(...)` helper, meaning all configuration lives under:

`PhCreative:<ConfigSectionName>`

### Config Section Name

`ApplicationLogMaintenanceOptions.ConfigSectionName = "AtsApply:ApplicationLogMaintenance"`

### appsettings.json Example

```json
{
  "PhCreative": {
    "AtsApply": {
      "ApplicationLogMaintenance": {
        "FirstRunTimeCron": "0 15 2 * * *",
        "Period": "1.00:00:00",
        "RetentionDays": 45
      }
    }
  }
}
```

Sensible defaults are configured so you only need to set values if you want to deviate from them.

### Details

`FirstRunTimeCron` (optional): cron expression for first run time

If missing/empty, defaults to `0 15 2 * * *` which is 02:15 daily.

`Period` (optional): `TimeSpan` in `d.hh:mm:ss` format
Defaults to `1.00:00:00` (daily).

`RetentionDays` (optional): number of days to keep raw attempt rows
Defaults to `45`.

## Operational Guidance

Recommended defaults:

* Run maintenance daily at `~02:15` (or similar).

* Retain raw data for 45 days.

* Keep monthly aggregates indefinitely.

* Common questions you can answer:

* Success/error rate over time (monthly totals)

* Error code trends (monthly error breakdown)

* Recent failure spikes (raw table queries by Status='E' and date window)