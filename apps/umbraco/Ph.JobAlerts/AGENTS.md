# AGENTS.md - Job Alerts

## Purpose
`Ph.JobAlerts` owns job alert subscriptions, daily alert generation, and the durable email send queue.

## Core Model
- External/manual HTTP triggers run the full alert cycle: query Azure AI Search / GTS, enqueue one alert per subscription/day, drain sends, and run maintenance.
- The internal Umbraco recurring scheduler should normally run in `MaintenanceOnly` mode, especially in Production and UAT. It must not query the search index in that mode; it only recovers/drains/purges queue rows and runs cleanup.
- Subscribers should receive at most one alert email per subscription per UTC bucket day.

## Durable Queue Rules
- Preserve idempotency via the unique `(SubscriptionId, BucketDate)` queue constraint.
- Do not reintroduce a synchronous in-memory send loop.
- Queue drain must use `IPendingSendRepository` to recover stale `InFlight`, claim batches, record outcomes, and purge old `Sent` / `Dead` rows.
- Sending should stay bounded by `MaxDegreeOfParallelism` and `BatchSize`.
- Subscription send counters must be updated through `IStorageService.RecordSendOutcomeAsync`; avoid per-row read-modify-write stats updates.
- Search/index errors during enqueue should not abort the entire cycle; skip the affected subscription and continue where possible.

## Configuration
- `PhCreative:Features:JobAlerts` is the site-level feature flag. When false, public sign-up/API behavior should stay unavailable and the recurring scheduler exits without doing work.
- `PhCreative:JobAlerts:SchedulerEnabled` only controls the internal Umbraco recurring scheduler. It does not disable manual/external HTTP triggers by itself.
- `PhCreative:JobAlerts:SchedulerMode` controls what the internal scheduler does when it is enabled; it does not change the external/manual trigger, which always runs the full generation path.
- Production should use the external scheduler for the full daily run and internal scheduler with:
  - `SchedulerEnabled: true`
  - `SchedulerMode: "MaintenanceOnly"`
  - `RecipientAllowlist: null`
- Staging/UAT should keep the recipient allowlist safety net and should also use `SchedulerMode: "MaintenanceOnly"` if the internal scheduler is enabled.
- Keep retention defaults conservative: short-lived `Sent` diagnostics, longer `Dead` triage.

## Development Tools
- Dashboard test/reset/smoke tools must remain Development-only and admin-only.
- Smoke tests must also require SMTP host to be localhost/loopback.
- The reset-all-tables action is intentionally destructive and must stay double-confirmed.

## Tests And Docs
- Add/update focused tests in `Ph.JobAlerts.Tests` when touching queue claiming, idempotency, scheduler mode, retry/dead-letter behavior, or configuration validation.
- Keep `README.md` aligned with operational behavior, especially the distinction between full generation and maintenance-only scheduler ticks.
