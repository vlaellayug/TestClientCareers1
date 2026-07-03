# AGENTS.md

## SmartRecruiters Import Wiring

SmartRecruiters supports two mutually exclusive import providers:

- `SmartRecruiters` uses `Posting/` and the public Posting API.
- `SmartRecruitersJobsApi` uses `JobsApi/` and the authenticated Jobs API.

Summary-skip is Jobs API only. Register `IExternalDataWithSignals<JobDetail>` and `IImportCapabilitiesService` only from `JobsApi/SmartComposer.cs`.

Do not register summary-skip for `Posting/`. The Posting API exposes `releasedDate`, not a reliable last-updated timestamp, so `Posting/SmartVacancyService` should implement only `IExternalDataService<PostingDetail>` and continue to fetch full details before hash comparison.

When changing fetch loops, preserve `SmartConfig.MaxIterations` as the list/search iteration cap. It applies to the Jobs API summary pass and full-fetch path, and to the Posting API full-fetch list pass.
