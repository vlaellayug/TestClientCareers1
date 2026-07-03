# AGENTS.md

## What This Project Is

`Ph.Import.Core` is the **pluggable import pipeline framework** for the Happydance careers site. It defines all the core abstractions (interfaces, base classes, models) that power job imports from external ATS platforms into Azure AI Search or Google Talent Solutions. It does not contain concrete ATS or storage implementations — those live in `Ph.Ats.*`, `Ph.Azure.Import`, and `Ph.Gts.Import`.

## Architecture

### Two Type Parameters

Nearly every service is generic over two types:

- **`T`** — the storage-side content model (e.g. `AzureJob`, `GtsJob`)
- **`N`** — the external/ATS content model (e.g. `BeameryJob`) — must implement `INewContent`

This pair flows through the entire pipeline.

### Import Pipeline Flow

```
IImportRunner.RunImportAsync()
  → [Background thread via BackgroundTaskQueue]
  → IImportService<T>.RunImportAsync()
      → IContentManagementService<T,N>.RunImportAndUpdateContentAsync()
          → IExternalDataService<N>.GetAllNewContentAsync()         // fetch from ATS
          → CreateCrudContentMapAsync()                             // diff against storage
              → IDataRepositoryService<T>.GetAllContentForComparison()
              → HasTheSameHash() (abstract — hash comparison)
              → produces ContentCrudData<T,N>: Create / Update / Delete lists
          → PerformContentUpdateAsync()
              → CreateNewContentAsync()   → IDataRepositoryService<T>.CreateContent()
              → UpdateExistingContentAsync() → IContentMapperService<T,N>.UpdateContentWithAsync()
              → DeleteExpiredContentAsync() → IDataRepositoryService<T>.DeleteContent()
      → [If HasChanges]:
          → ILookupGenerationService<T>.GenerateLookupsAsync()      // filter facets
          → ISiteMapXmlService<T>.GenerateSiteMapAsync()            // SEO sitemap
          → IEventLookupGenerationService.GenerateEventLookups()    // hook to generate facets for events service
          → Clear XmlFeed/ disk cache                               // clear cached data
      → IImportLogService.LogEntry()                                // DB + file audit log
      → SignalR "Ph.Import Completed"                               // Tells UI import finished
```

### Key Design Points

- **Semaphore lock** prevents concurrent imports.
- **`UpdateDelay`** (default 5 s) gives the storage backend time to commit before lookup regeneration.
- **Hash-based diffing**: `HasTheSameHash()` compares serialised JSON; mark volatile fields (e.g. timestamps) with `[JsonIgnore]` to exclude from comparison.
- **`ContentEqualityComparer`** compares `INewContent` by `Identifier` (case-insensitive) — used in LINQ set operations.
- **Error emails are throttled** to one per 6-hour window per `<T, N>` type pair via `IImportErrorThrottle<T,N>` (singleton).
- **Safety threshold**: import aborts if the external source returns fewer than `ImportConfig.MinExpectedJobs` items (default 1), preventing accidental mass-deletes.
- **Provider discovery**: `ProviderComposerBase.GetAssembliesOfType<T>()` scans all `Ph.*` assemblies at runtime via reflection to find `IAtsProviderComposer` / `IIndexProviderComposer` implementations — adding a new provider just requires implementing the correct interface.

### Summary-Skip Optimization

The default pipeline (above) calls `IExternalDataService<N>.GetAllNewContentAsync()` which, for ATS providers that require a per-job detail fetch (e.g. Ashby, iCIMS, SmartRecruiters), means fanning out thousands of HTTP calls on every import — most of which return unchanged data.

When `ImportConfig.EnableFastImport` is true (the default), the summary-skip optimization lets these providers fetch a cheap **summary list** first, compare each entry's source-side modified timestamp against the one persisted at the previous import, and **only fan out detail calls for jobs whose timestamp has actually moved**. When false, every import takes the full detail-fetch path even if the ATS implements the signal interfaces.

#### Contracts

Three interfaces compose the opt-in:

- **`ISourceChangeSignal`** (in `Ph.BasePackage.Core`) — implemented by the ATS-side content model alongside `INewContent`. Exposes `DateTimeOffset? SourceUpdatedAt`. The management service reads this when persisting a job so the next import has something to compare against.
- **`IExternalDataWithSignals<N>`** — sibling to `IExternalDataService<N>`. Exposes `GetSummariesAsync()` (returns `JobChangeSignal(Identifier, SourceUpdatedAt)` records) and `GetDetailsAsync(ids)` (fetches detail for a subset). Both interfaces are typically implemented by the same `*VacancyService` class.
- **`IImportCapabilitiesService`** — small non-generic helper that reports `SupportsSummarySkip`. Each ATS composer registers an implementation (default: false). The dashboard reads this to decide whether to show the "Fast" mode option.

When all three are wired up, the management service casts `IExternalDataService<N>` to `IExternalDataWithSignals<N>` at runtime. The cast failing is harmless — the pipeline falls back to the existing full-fetch path.

#### Storage-side schema

The Azure index gains a `SourceUpdatedAt` (`DateTimeOffset?`, filterable) field on `AzureJob`. It's populated alongside `Hash` in `CreateContentFromAsync` and projected in `GetAllContentForComparison`. **Adding this field to an existing index requires either dropping/recreating the index or running the additive Azure Search schema update — the project does not auto-migrate index schemas.**

#### Pipeline flow with summary-skip active

```
ManagementServiceBase.RunImportAndUpdateContentAsync()
  → ShouldBypassSummarySkipAsync(forceUpdate, bypassSummarySkipRequested, manualTrigger)
      → returns true if forceUpdate || bypassSummarySkipRequested
                 || EnableFastImport == false
                 || externalDataService is not IExternalDataWithSignals<N>
                 || (scheduled trigger AND periodic refresh window has elapsed)
  → CreateCrudContentMapAsync()
      → if bypass: full IExternalDataService<N>.GetAllNewContentAsync()
      → else:      IExternalDataWithSignals<N>.GetSummariesAsync()
                   + IExternalDataWithSignals<N>.GetDetailsAsync(idsNeedingDetail)
      → diff loop:
          - matched job, hash same, timestamp same          → no-op
          - matched job, hash same, timestamp DIFFERS       → ContentCrudData.JobsToRefreshTimestamp
          - matched job, hash differs                       → ContentCrudData.ContentToUpdate
          - missing-from-index, present-in-summary          → ContentCrudData.ContentToCreate
          - present-in-index, missing-from-summary          → ContentCrudData.ContentToDelete
                                                              (UNLESS in UnchangedIds — skipped jobs are NOT deletes)
  → PerformContentUpdateAsync()
      → existing Create/Update/Delete
      → MergeTimestampPatchesBatchedAsync(JobsToRefreshTimestamp)  // partial Azure Merge: ONLY SourceUpdatedAt
                                                                   // — no webhook, no cache invalidation
```

#### Periodic safety net

Source `updatedAt` is only trustworthy as far as the ATS bumps it on every meaningful content change. ATS-side bugs that fail to bump `updatedAt` would otherwise leave a job stale forever. The safety net:

- **`ImportConfig.FullRefreshInterval`** (default 1 day) — any scheduled import that runs more than this long after the last successful full-refresh is auto-promoted to full-fetch. Hash compare still runs, so unchanged jobs aren't rewritten.
- **`ImportConfig.FullRefreshHourOfDay`** (default null) — optional fixed hour (0-23 server local time) at which the next scheduled run is auto-promoted. Useful for pinning the expensive refresh to a quiet window.
- **`hdImportLog.WasFullRefresh`** (bit column) — records whether a given import took the full path. Queried by `IImportLogService.GetLastFullRefreshAtAsync` to drive the interval check.
- **Empty-index belt-and-braces** — when `currentJobs.Count == 0` (fresh deploy, index dropped/recreated), `AzureManagementServiceBase` forces full refresh regardless of schedule.

**Manual triggers from the dashboard skip the periodic safety net entirely.** The operator's mode selection (Fast / Full / Force) is honoured exactly. The scheduler is the sole owner of drift prevention. This is detected via the `manualTrigger` flag that flows from `JobImportController` (true when `user` is non-empty) through the pipeline.

#### Identifier sanitisation

Azure Search keys are sanitised (lowercased, stripped of non-alphanumeric chars). The summary endpoint returns raw ATS ids. Without sanitisation the comparison would silently mismatch and the optimization would never engage. `FetchNewJobsWithSignalsAsync` accepts a `sanitizeSummaryIdentifier` projection — `AzureManagementServiceBase` passes `validIdentifierService.EnsureValidIdentifier`. The raw id is still used when calling `GetDetailsAsync` (the ATS doesn't know about Azure's sanitisation).

#### Detail-fetch failure handling

When `GetDetailsAsync` returns fewer details than requested AND any `Danger` alert is present, the pipeline aborts with `InvalidOperationException`. Without this, transient detail failures would silently leak — the missing jobs end up in neither the create nor the update bucket, and the diff loop would queue them for deletion. A shortfall *without* a Danger alert is tolerated as legitimate "job unpublished between summary and detail" behaviour.

#### Summary-fetch failure handling

The first thing `FetchNewJobsWithSignalsAsync` does after calling `GetSummariesAsync` is check for `Danger` alerts on the response. If any are present the import aborts with `InvalidOperationException` *before* the diff loop runs. This is paired with — not redundant with — the existing `MinExpectedJobs` and delete-cap guards:

- A full failure (HTTP 5xx, OAuth refused, exception) typically leaves `Data` null/empty, so `MinExpectedJobs` would have caught it. The new Danger-alert guard catches it sooner and with a clearer message.
- A **truncated** 200 response is the dangerous case: the body looks valid, contains some jobs, and the diff loop would interpret every missing job as "deleted from source." The delete cap (`MaxDeletePercentageThreshold`) is the broader safety net but it's a percentage with an absolute floor (`MaxDeleteAbsoluteFloor`, default 10) that exempts very small tenants. Aborting on the Danger alert ensures small tenants are also protected.
- ATS providers must add a `Danger` alert on any failure to fetch summaries — the Ashby and iCIMS implementations both do this on `Success == false`. Info and Warning alerts are normal progress messages and don't trigger the abort.

#### Delete cap

Independent of summary-skip but in the same defensive family: `ManagementServiceBase.EnforceDeleteCapAsync` aborts the import when the proposed delete count exceeds `MaxDeletePercentageThreshold` (default 25%). Protects against the case where an ATS API silently returns a partial summary (pagination failure, transient outage, etc.) that would otherwise be interpreted as "everything missing was deleted."

- The cap is in `ImportConfig` — `MaxDeletePercentageThreshold` (`int?`, default 25, `null` disables) and `MaxDeleteAbsoluteFloor` (`int`, default 10).
- `MaxDeleteAbsoluteFloor` skips the percentage check on tenants with fewer than N indexed jobs — deleting 3 of 10 jobs is a normal day, not a catastrophe.
- The cap applies to BOTH summary-skip and full-fetch paths. It applies on the Azure and GTS subclasses.
- `forceUpdate = true` does NOT bypass the cap. Force is about overriding hash compare, not about authorising mass deletes. If an operator genuinely needs to mass-delete (e.g. switching tenants), raise the threshold via config temporarily.
- On abort, a Danger alert lands on the `ContentUpdateResult` and surfaces in the dashboard log + DB audit row.

#### Onboarding a new ATS

Four questions to answer per provider before wiring up summary-skip:

1. **Does the summary endpoint expose a per-job modified timestamp?** If no, the provider stays on the full-fetch path. No code changes required — just don't implement `IExternalDataWithSignals<N>`.
2. **What timezone is the timestamp in?** Verify that the projection in your `*VacancyService.GetSummariesAsync` produces a `DateTimeOffset` that round-trips through storage and back without drift. The Ashby projection (`AshbyVacancyService.ToOffsetUtc`) is a good template — it stamps `DateTimeKind.Utc` explicitly. iCIMS' string format requires parsing.
3. **Does the ATS bump `updatedAt` reliably on every meaningful content change?** This is an ATS-quality concern, not ours. Mitigation is `FullRefreshInterval` — tune per tenant if drift becomes a noticeable issue.
4. **Does the summary endpoint guarantee returning ALL current jobs?** If paginated, verify the implementation walks the full set before returning. A partial summary fetch would be treated as "jobs deleted from ATS" by the diff loop. The forthcoming delete-cap config (see follow-up tasks) protects against this for all providers.

Add a focused per-ATS integration test asserting the round-trip: stored `SourceUpdatedAt` matches against an unchanged summary entry → optimization fires; differs → detail is fetched.

#### Dashboard modes

The Vacancies dashboard exposes three update modes (see `Ph.App_Plugins/wwwroot/PhVacancies`):

- **Fast** — uses summary-skip. Only visible when `ImportConfig.EnableFastImport` is true and `IImportCapabilitiesService.SupportsSummarySkip` is true.
- **Full** — bypasses summary-skip but still hash-compares; only changed jobs are written.
- **Force** — bypasses summary-skip AND hash-compare; every job is rewritten, every webhook fires.

`bypassSummarySkipRequested` (set by Full mode) and `forceUpdate` (set by Force mode) both flow through the pipeline as explicit caller intent and override every other gate.

### Database

`DatabaseTableComposer` / `LogTableComponent` creates the `hdImportLog` table via Umbraco's migration system on startup. Do not add schema changes here without also creating a migration.

### Configuration

Bound from `appsettings.json` section `Import` → `ImportConfig`. Key properties:

| Property | Default | Purpose |
|---|---|---|
| `AtsProvider` | — | Which ATS to use |
| `IndexProvider` | — | `AzureSearch` or `GTS` |
| `MinExpectedJobs` | 1 | Abort threshold |
| `AllowZeroJobs` | false | Skip threshold check |
| `CheckForDuplicateJobs` | false | De-dupe by Identifier |
| `ErrorEmailAddress` | — | Error notification recipient |
| `MaxLogRetentionDays` | 30 | Log pruning |
| `IdUrlPosition` | — | 1-based URL segment index for job ID |
| `EnableFastImport` | true | Allows summary-skip Fast mode for ATS providers that expose a source-side modified timestamp. Set false to force full detail fetches while retaining hash compare. |
| `FullRefreshInterval` | 1 day | Summary-skip: max age of last full refresh before scheduled imports auto-promote to full-fetch |
| `FullRefreshHourOfDay` | null | Summary-skip: optional fixed hour (0-23, server local) for the auto-promoted refresh |
| `MaxDeletePercentageThreshold` | 25 | Safety cap: abort if a single import would delete more than this % of indexed jobs. <c>null</c> disables. |
| `MaxDeleteAbsoluteFloor` | 10 | Skip the % check when the index has fewer jobs than this — the threshold is too jumpy on small tenants. |

### Adding a New Interface Implementation

Follow existing base class pattern:

1. Implement relevant interface (e.g. `IDataRepositoryService<T>`)
2. Extend corresponding `*Base` class where one exists
3. Register via `IAtsProviderComposer` or `IIndexProviderComposer` in the provider project — not directly in this project
4. Do not add concrete ATS or storage logic here

## Test

Tests in `Ph.Import.Tests`.
