# AGENTS.md

## SmartRecruiters Import Signals

SmartRecruiters has two supported job-fetch APIs:

- `PostingService` / Posting API: public published postings only.
- `JobsService` / Jobs API: authenticated jobs endpoint.

Only the Jobs API has a reliable modified timestamp for summary-skip. Keep `JobDetail` wired to `ISourceChangeSignal` via `updatedOn`.

Do not use Posting API `releasedDate` as `SourceUpdatedAt`. It is a release/publication timestamp, not a general update timestamp, and can miss content edits. `PostingDetail` should stay as plain `INewContent`; the Posting API must use full list + detail fetch with hash comparison.

`SmartConfig.MaxIterations` caps list/search fetch iterations for both services. Each SmartRecruiters list/search request returns up to 100 records, so the list cap is `MaxIterations * 100`; detail fan-out happens after that capped list is collected.

## Tests

Tests go in `Ph.Ats.SmartRecruiters.Tests`
