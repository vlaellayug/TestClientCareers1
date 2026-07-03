using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.BasePackage.Webhooks;
using Ph.Import.Core;
using Ph.Import.Core.Extensions;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Scoping;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// The service responsible for synchronising content between the ATS <see cref="INewContent"/> and Azure Search Index storing <see cref="AzureJob"/>
    /// </summary>
    /// <remarks>
    /// Also see <see cref="ManagementServiceBase{T, N}"/>
    /// </remarks>
    public class AzureManagementServiceBase<N> : ManagementServiceBase<AzureJob, N> where N : class, INewContent
    {
        private readonly ICoreScopeProvider coreScopeProvider;
        private readonly IValidIdentifierService validIdentifierService;

        public AzureManagementServiceBase(ICoreScopeProvider coreScopeProvider, IDataRespositoryService<AzureJob> azureDataService, IContentMapperService<AzureJob, N> contentMapperService, IExternalDataService<N> externalDataService, IOptions<ImportConfig> importConfig,
            ILogger<ManagementServiceBase<AzureJob, N>> logger, IImportHubClientService hubClientService, IHashCodeGenerator hashCodeGenerator, ICacheManagementService<AzureJob> cacheManagementService, IValidIdentifierService validIdentifierService, IRawLookupGenerationService<N>? rawLookupGenerationService = null, IImportLogService? importLogService = null)
            : base(azureDataService, contentMapperService, externalDataService, importConfig, logger, hubClientService, hashCodeGenerator, cacheManagementService, rawLookupGenerationService, importLogService)
        {
            this.coreScopeProvider = coreScopeProvider;
            this.validIdentifierService = validIdentifierService;
        }

        /// <summary>
        /// Creates a new Azure job vacancy model from the passed in ATS vacancy
        /// </summary>
        /// <param name="content">The ATS content</param>
        /// <param name="alerts">Collection of alerts that can be added to</param>
        /// <returns>An Azure job vacancy model</returns>
        public override async Task<AzureJob?> CreateContentFromAsync(N content, List<AlertModel> alerts, CancellationToken cancellationToken = default)
        {
            try
            {
                this.OnContentItemCreating?.Invoke(this, new ContentCreatingEventArgs()
                {
                    ContentModel = content
                });

                var newContent = new AzureJob()
                {
                    UpdateDate = DateTime.Now,
                    Hash = content.GetUniqueHashCode(this.hashCodeGenerator),
                    SourceUpdatedAt = (content as ISourceChangeSignal)?.SourceUpdatedAt,
                };

                await contentMapperService.UpdateContentWithAsync((AzureJob)newContent, (N)content, alerts);

                this.OnContentItemCreated?.Invoke(this, new ContentCreatedEventArgs<AzureJob>() { ContentCreated = newContent, ContentModel = content });

                return newContent;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating job content for {Title} ({Identifier}) during import from {DataSourceName}", content.Title, content.Identifier, this.importConfig.DataSourceName);

                var alert = new AlertModel(AlertType.Danger, $"Error creating job: {content.Title} ({content.Identifier})");
                alerts.Add(alert);
                await this.hubClientService.SendAlertAsync(alert, cancellationToken);

                return null;
            }
        }

        /// <summary>
        /// Creates a mapping of content that requires updating, content that requires updating and content that is to be deleted.
        /// This implementation uses a high-performance dictionary-based approach to "diff" the new and current content in a single pass.
        /// </summary>
        /// <param name="forceUpdate">Whether to force update content that doesn't appear to have changed</param>
        /// <returns>A model that contains all the mapped data</returns>
        public override async Task<ContentCrudData<AzureJob, INewContent>> CreateCrudContentMapAsync(ContentUpdateResult contentUpdateResult, bool forceUpdate = false, CancellationToken cancellationToken = default, bool bypassSummarySkipRequested = false, bool manualTrigger = false)
        {
            var crudData = new ContentCrudData<AzureJob, INewContent>
            {
                ForceUpdate = forceUpdate
            };

            // 1. Decide whether the summary-skip optimization applies on this run.
            //    Bypassing is the safe default whenever bypassSummarySkipRequested (Full Update mode), forceUpdate,
            //    no signals interface, or — for SCHEDULED runs only — the periodic refresh window has
            //    elapsed. Manual runs honour the operator&apos;s mode selection exactly. See ShouldBypassSummarySkipAsync.
            bool bypassSummarySkip = await ShouldBypassSummarySkipAsync(forceUpdate, cancellationToken, bypassSummarySkipRequested, manualTrigger);
            contentUpdateResult.WasFullRefresh = bypassSummarySkip;

            // 2. Kick off the Azure Index Fetch.
            //    We always need currentJobs; on the bypass path we can also kick off the full ATS fetch in
            //    parallel with it (they have no dependency on each other). On the summary-skip path we must
            //    await currentJobs first because the helper needs the persisted SourceUpdatedAt values to
            //    decide which details to fetch.
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"About to retrieve the current jobs from Azure Index using {dataRepositoryService.GetType().Name} (running in background)..."));

            var currentJobsTask = dataRepositoryService.GetAllContentForComparison(cancellationToken);

            // Start the bypass-path fetch in parallel when we&apos;ve already decided to bypass. This restores the
            // pre-optimisation parallelism for Full / Force / no-signals-interface runs — the
            // currentJobs and the full ATS fetch have no dependency on each other.
            Task<List<N>>? bypassFetchTask = null;
            if (bypassSummarySkip)
            {
                bypassFetchTask = GetNewJobsWithSafetyCheckAsync(contentUpdateResult, cancellationToken);
            }

            var currentJobs = await currentJobsTask;
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Fetched {currentJobs.Count} existing jobs from Azure Index..."), logger);

            // Belt-and-braces: when the index is empty (fresh deploy, manually dropped/recreated for schema changes,
            // etc.) there&apos;s nothing to skip against, so force the full-refresh path explicitly. The summary-skip
            // path would *happen* to do the right thing because every summary entry falls through to "new job, fetch
            // detail" — but doing this explicitly avoids one redundant summary API call and makes the intent obvious
            // in logs.
            //
            // Note: when currentJobs is empty we&apos;re by definition on the first-ever import, so the parallel
            // bypassFetchTask above wasn&apos;t kicked off — start it here. There&apos;s no useful work to overlap
            // against an empty currentJobs anyway, so the lost parallelism is irrelevant.
            if (!bypassSummarySkip && currentJobs.Count == 0)
            {
                await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, "Azure Index is empty — forcing full refresh on this import regardless of schedule."), logger);
                bypassSummarySkip = true;
                contentUpdateResult.WasFullRefresh = true;
                bypassFetchTask = GetNewJobsWithSafetyCheckAsync(contentUpdateResult, cancellationToken);
            }

            List<N> allNewJobs;
            HashSet<string> unchangedIds;

            if (bypassFetchTask is not null)
            {
                // Bypass / Full / Force / first-run path — collect the already-in-flight full fetch and treat
                // every job as a candidate for the diff loop.
                allNewJobs = await bypassFetchTask;
                unchangedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
            else
            {
                // Summary-skip path — the helper needs currentJobs (already awaited above) to compare
                // persisted SourceUpdatedAt values against the incoming summaries.
                (allNewJobs, unchangedIds) = await FetchNewJobsWithSignalsAsync(
                    contentUpdateResult,
                    currentJobs,
                    job => job.Id,
                    job => job.SourceUpdatedAt,
                    forceUpdate,
                    bypassSummarySkip: false,
                    cancellationToken,
                    // Azure Search keys are sanitised — see AzureValidIdentifierService. Without this the summary
                    // lookup compares a raw ATS id against the sanitised stored key and silently misses; every
                    // unchanged job would fall into "fetch detail" on every import (issue A).
                    sanitizeSummaryIdentifier: validIdentifierService.EnsureValidIdentifier);
            }

            foreach (var id in unchangedIds)
            {
                crudData.UnchangedIds.Add(id);
            }

            // ---- Build NEW jobs dictionary (case insensitive keys) ----
            var newJobsByKey = await BuildNewJobsByKeyAsync(allNewJobs, j => validIdentifierService.EnsureValidIdentifier(j.Identifier), "Azure", contentUpdateResult, cancellationToken);

            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Fetched {allNewJobs.Count} new jobs from {importConfig.DataSourceName} (after de-duplicating by key: {newJobsByKey.Count} unique jobs)."), logger);

            // ---- Optional raw lookups (if configured by inheriting class) ----
            if (rawLookupGenerationService is not null)
            {
                var rawAlerts = await GenerateRawLookupsIfConfiguredAsync(newJobsByKey.Values, cancellationToken);
                contentUpdateResult.Messages.AddRange(rawAlerts);
            }

            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Fetched {allNewJobs.Count} new jobs from {importConfig.DataSourceName} (after de-duplicating by key: {newJobsByKey.Count} unique jobs)."), logger);

            // ---- Build CURRENT jobs dictionary ----
            var currentJobsDict = new Dictionary<string, AzureJob>(StringComparer.OrdinalIgnoreCase);

            foreach (var job in currentJobs)
            {
                if (job is null || string.IsNullOrEmpty(job.Id)) continue;

                // Azure sometimes returns phantom duplicates; keep the first
                currentJobsDict.TryAdd(job.Id, job);
            }

            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, "Comparing new and existing jobs..."), logger);

            // ---- Mark summary-skipped jobs as accounted for ----
            // When the summary-skip pipeline determined that a job is unchanged at source, it does NOT
            // appear in newJobsByKey (no detail was fetched). Without this step the diff loop below would
            // treat it as expired and queue it for deletion. Remove them from currentJobsDict so they
            // remain in the index untouched.
            if (crudData.UnchangedIds.Count > 0)
            {
                foreach (var id in crudData.UnchangedIds)
                {
                    currentJobsDict.Remove(id);
                }
            }

            // ---- Diff in one pass ----
            foreach (var kvp in newJobsByKey)
            {
                var key = kvp.Key;
                var newJob = kvp.Value;

                if (currentJobsDict.TryGetValue(key, out var currentJob))
                {
                    // JOB EXISTS:
                    // Check if it needs an update (hash is different or forceUpdate is on)
                    if (forceUpdate || !HasTheSameHash(currentJob, newJob))
                    {
                        var jobToUpdate = await CreateContentFromAsync(newJob, contentUpdateResult.Messages, cancellationToken);

                        if (jobToUpdate is not null && !string.IsNullOrEmpty(jobToUpdate.Identifier))
                        {
                            // Add to the UPDATE list
                            crudData.ContentToUpdate.Add(new ContentMap<AzureJob, INewContent>(currentJob, newJob, true)
                            {
                                ContentToUpdate = jobToUpdate
                            });
                        }
                    }
                    else
                    {
                        // Hash is the same — content hasn&apos;t meaningfully changed. But check whether the
                        // source-side timestamp has moved on: if it has, we MUST persist the new timestamp
                        // (otherwise the next import sees stale stored value, re-fetches detail, hashes the same
                        // payload, lands here again — looping indefinitely on every import). We refresh ONLY
                        // the SourceUpdatedAt field via a partial-update — no content rewrite, no webhook, no
                        // frontend cache invalidation. See issue C in the code review.
                        var newSourceUpdatedAt = (newJob as ISourceChangeSignal)?.SourceUpdatedAt;
                        if (newSourceUpdatedAt != currentJob.SourceUpdatedAt)
                        {
                            crudData.JobsToRefreshTimestamp.Add(new TimestampRefresh(currentJob.Id, newSourceUpdatedAt));
                        }
                    }
                    // Remove from the dictionary. This item is "accounted for".
                    currentJobsDict.Remove(key);
                }
                else
                {
                    // NEW JOB:
                    // Job does not exist in the current index.
                    var jobToCreate = await CreateContentFromAsync(newJob, contentUpdateResult.Messages, cancellationToken);

                    if (jobToCreate is not null && !string.IsNullOrEmpty(jobToCreate.Identifier))
                    {
                        // Add to the CREATE list
                        crudData.ContentToCreate.Add(jobToCreate);
                    }
                }
            }

            // JOBS TO DELETE:
            // Any jobs left in currentJobsDict were NOT in the new feed and were NOT marked as
            // summary-skipped (unchanged at source). They are expired.
            crudData.ContentToDelete.AddRange(currentJobsDict.Values);

            // Safety: abort the import if the proposed delete count exceeds the configured cap. Protects
            // against a partial summary or transient ATS API failure being interpreted as "everything was
            // deleted." See ImportConfig.MaxDeletePercentageThreshold.
            await EnforceDeleteCapAsync(crudData.ContentToDelete.Count, currentJobs.Count, contentUpdateResult, cancellationToken);

            // Log final counts
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Found {crudData.ContentToUpdate.Count} jobs that require updating."), logger);
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Found {crudData.ContentToCreate.Count} new jobs to create."), logger);
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Found {crudData.ContentToDelete.Count} jobs that will be deleted."), logger);

            this.OnContentCrudDataCreated?.Invoke(this, new ContentCrudEventArgs<AzureJob> { CrudData = crudData });

            return crudData;
        }

        /// <summary>
        /// This takes the mapping and updates any content that requires updating
        /// </summary>
        /// <param name="crudData">The mapping</param>
        /// <param name="messages">The collection of messages to append to</param>
        public override async Task UpdateExistingContentAsync(ContentCrudData<AzureJob, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default)
        {
            this.OnUpdatingContent?.Invoke(this, new ContentCrudEventArgs<AzureJob>() { CrudData = crudData, Messages = messages });

            var jobs = crudData.ContentToUpdate.Where(x => x.RequiresUpdating).Select(x => x.ContentToUpdate).ToList();

            var cacheDeleteTasks = jobs.Select(job => cacheManagementService.DeleteCachedContentAsync(job.Identifier, cancellationToken));

            var deleteResults = await Task.WhenAll(cacheDeleteTasks);
            int cachedCount = deleteResults.Count(deleted => deleted);

            await messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"Deleted {cachedCount} jobs from cache..."), logger, hubClientService);

            await messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"About to update {jobs.Count} existing jobs..."), logger, hubClientService);

            var result = await dataRepositoryService.UpdateContent(jobs, cancellationToken);

            await messages.AddAndLiveLogAsync(result, logger, hubClientService);

            this.OnUpdatedContent?.Invoke(this, new ContentCrudEventArgs<AzureJob>() { CrudData = crudData, Messages = messages });
        }

        /// <summary>
        /// This takes the mapping and deletes any content marked for deletion
        /// </summary>
        /// <param name="crudData">The mapping</param>
        /// <param name="messages">The collection of messages to append to</param>
        public override async Task DeleteExpiredContentAsync(ContentCrudData<AzureJob, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default)
        {
            this.OnDeletingContent?.Invoke(this, new ContentCrudEventArgs<AzureJob>()
            {
                CrudData = crudData,
                Messages = messages
            });

            await messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"About to delete {crudData.ContentToDelete.Count} existing jobs..."), logger, hubClientService);

            var ids = crudData.ContentToDelete.Select(x => x.Id).ToList();

            var result = await dataRepositoryService.DeleteContent(ids, cancellationToken);

            await hubClientService.SendInfoAlertAsync("Removing jobs that have been deleted from disk cache", cancellationToken);

            var cacheDeleteTasks = ids.Select(jobId => cacheManagementService.DeleteCachedContentAsync(jobId, cancellationToken));

            await Task.WhenAll(cacheDeleteTasks);

            await messages.AddAndLiveLogAsync(result, logger, hubClientService);

            this.OnDeletedContent?.Invoke(this, new ContentCrudEventArgs<AzureJob>()
            {
                CrudData = crudData,
                Messages = messages
            });
        }

        /// <summary>
        /// Takes a list of job IDs and deletes the corresponding jobs
        /// </summary>
        /// <param name="ids">The job identifiers</param>
        /// <param name="messages">Logging messages</param>
        public override async Task DeleteExpiredContentIdsAsync(List<string> ids, List<AlertModel> messages, CancellationToken cancellationToken = default)
        {
            var result = await dataRepositoryService.DeleteContent(ids, cancellationToken);

            var cacheDeleteTasks = ids.Select(jobId => cacheManagementService.DeleteCachedContentAsync(jobId, cancellationToken));

            await Task.WhenAll(cacheDeleteTasks);

            await hubClientService.SendInfoAlertAsync("Removing jobs that have been deleted from disk cache", cancellationToken);

            await messages.AddAndLiveLogAsync(result, logger, hubClientService);
        }

        /// <summary>
        /// Overide this method to compare new and old content based on their cryptographic hash
        /// </summary>
        /// <param name="currentContent">The current Azure job content</param>
        /// <param name="newContent">The new job content from the ATS</param>
        /// <returns>True if they are considered unchanged; otherwise false</returns>
        /// <remarks>
        /// Note that the hashing function serialises content to JSON using the registered <see cref="IHashCodeGenerator"/> 
        /// Therefore you can ignore properties from being hashed by adding the <see cref="System.Text.Json.Serialization.JsonIgnoreAttribute"/> to the property you wish to ignore (eg. dates or other volatile properties)
        /// </remarks>
        public override bool HasTheSameHash(AzureJob currentContent, INewContent newContent)
        {
            if (currentContent == null || newContent == null)
            {
                return false;
            }

            string vacancyJobHash = newContent.GetUniqueHashCode(this.hashCodeGenerator);

            return vacancyJobHash.Equals(currentContent.Hash, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Performs the content update and publishes a <see cref="JobImportedNotification"/> to notify subscribers of the changes.
        /// </summary>
        /// <param name="crudData">The CRUD data containing items to create, update, and delete</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>The result of the content update operation</returns>
        public override async Task<ContentUpdateResult> PerformContentUpdateAsync(ContentCrudData<AzureJob, INewContent> crudData, CancellationToken cancellationToken = default)
        {
            var result = await base.PerformContentUpdateAsync(crudData, cancellationToken);

            // ---- Timestamp-only refresh (issue C) ----
            // Apply *after* the main CRUD pass so a successful create/update of these documents on the previous
            // run isn&apos;t fighting with our partial-merge. These writes intentionally bypass HasChanges, the
            // webhook, and the frontend cache invalidation — they exist only to persist the new SourceUpdatedAt
            // so the next import doesn&apos;t keep refetching the unchanged job.
            if (crudData.HasJobsToRefreshTimestamp && dataRepositoryService is IAzureTimestampRefresher refresher)
            {
                try
                {
                    var patches = crudData.JobsToRefreshTimestamp
                        .Select(r => new AzureJobTimestampPatch { Id = r.Id, SourceUpdatedAt = r.SourceUpdatedAt })
                        .ToList();

                    var refreshAlert = await refresher.RefreshSourceTimestamps(patches, cancellationToken);
                    await result.Messages.AddAndLiveLogAsync(refreshAlert, logger, hubClientService);
                }
                catch (Exception ex)
                {
                    // Non-fatal: a failed refresh just means the next import will re-fetch detail for these
                    // jobs and try again. Don&apos;t set HasErrors — this doesn&apos;t indicate a real import problem.
                    logger.LogWarning(ex, "Failed to refresh SourceUpdatedAt for {Count} {ContentType}(s) — they will be re-fetched on the next import.", crudData.JobsToRefreshTimestamp.Count, contentName);
                    await hubClientService.SendWarningAlertAsync($"Could not refresh stored timestamps for {crudData.JobsToRefreshTimestamp.Count} {contentName}(s). They will be re-fetched on the next import. ({ex.Message})", cancellationToken: cancellationToken);
                }
            }

            var deletedIds = crudData.ContentToDelete.Select(x => x.Id).ToArray();
            var newIds = crudData.ContentToCreate.Select(x => x.Id).ToArray();
            var updatedIds = crudData.ContentToUpdate
                .Where(x => x.RequiresUpdating)
                .Select(x => x.ContentToUpdate.Id)
                .Concat(newIds)
                .ToArray();

            // Note: JobsToRefreshTimestamp deliberately does NOT contribute to any of the arrays below. The
            // frontend treats UpdatedIds as &quot;invalidate cache for these jobs&quot;, and a timestamp-only refresh
            // does not change anything the frontend cares about (the hash was identical), so triggering cache
            // invalidation for it would be wrong.

            // Only publish notification if there are actual changes
            if (deletedIds.Length > 0 || updatedIds.Length > 0 || newIds.Length > 0)
            {
                using var scope = coreScopeProvider.CreateCoreScope(autoComplete: true);
                scope.Notifications.Publish(new JobImportedNotification
                {
                    DeletedIds = deletedIds,
                    UpdatedIds = updatedIds,
                    NewIds = newIds
                });
            }

            return result;
        }

        #region Events

        /// <summary>
        /// Raised before a new content item is created
        /// </summary>
        public event EventHandler<ContentCreatingEventArgs>? OnContentItemCreating;

        /// <summary>
        /// Raised after a new content item has been created
        /// </summary>
        public event EventHandler<ContentCreatedEventArgs<AzureJob>>? OnContentItemCreated;

        /// <summary>
        /// Raised before the CRUD mapping is created
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<AzureJob>>? OnContentCrudDataCreated;

        /// <summary>
        /// Raised before existing content list is deleted
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<AzureJob>>? OnDeletingContent;

        /// <summary>
        /// Raised after existing content list is deleted
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<AzureJob>>? OnDeletedContent;

        /// <summary>
        /// Raised before existing content list is updated
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<AzureJob>>? OnUpdatingContent;

        /// <summary>
        /// Raised after existing content list has been updated
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<AzureJob>>? OnUpdatedContent;

        #endregion Events
    }
}
