using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Models;
using Ph.SignalR;
using Ph.SignalR.Hubs;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// The base service responsible for synchronising content between the external data repository (eg. ATS) and the local storage (eg. Azure Index or GTS etc)
    /// </summary>
    public abstract class ManagementServiceBase<T, N> : IContentManagementService<T, N>
        where T : class
        where N : class, INewContent
    {
        protected readonly IDataRespositoryService<T> dataRepositoryService;
        protected readonly IContentMapperService<T, N> contentMapperService;
        protected readonly IExternalDataService<N> externalDataService;
        protected readonly ImportConfig importConfig;
        protected readonly ILogger logger;
        protected readonly IImportHubClientService hubClientService;
        protected readonly IHashCodeGenerator hashCodeGenerator;
        protected readonly ICacheManagementService<T> cacheManagementService;
        protected readonly IRawLookupGenerationService<N>? rawLookupGenerationService;
        protected readonly IImportLogService? importLogService;
        protected readonly string contentName;

        public ManagementServiceBase(IDataRespositoryService<T> dataRepositoryService, IContentMapperService<T, N> contentMapperService, IExternalDataService<N> externalDataService, IOptions<ImportConfig> importConfig,
            ILogger<ManagementServiceBase<T, N>> logger, IImportHubClientService hubClientService, IHashCodeGenerator hashCodeGenerator, ICacheManagementService<T> cacheManagementService, IRawLookupGenerationService<N>? rawLookupGenerationService = null, IImportLogService? importLogService = null)
        {
            this.dataRepositoryService = dataRepositoryService ?? throw new ArgumentNullException(nameof(dataRepositoryService));
            this.contentMapperService = contentMapperService ?? throw new ArgumentNullException(nameof(contentMapperService));
            this.externalDataService = externalDataService ?? throw new ArgumentNullException(nameof(externalDataService));
            this.importConfig = importConfig.Value ?? throw new ArgumentNullException(nameof(importConfig));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.hashCodeGenerator = hashCodeGenerator ?? throw new ArgumentNullException(nameof(hashCodeGenerator));
            this.cacheManagementService = cacheManagementService ?? throw new ArgumentNullException(nameof(cacheManagementService));
            this.rawLookupGenerationService = rawLookupGenerationService;
            this.importLogService = importLogService;
            contentName = this.importConfig.ImportContentType;
        }

        /// <summary>
        /// Creates a new content from the passed in external data
        /// </summary>
        /// <param name="content">The ATS content</param>
        /// <param name="alerts">Collection of alerts that can be added to</param>
        /// <returns>A new content model</returns>
        public abstract Task<T?> CreateContentFromAsync(N content, List<AlertModel> alerts, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a mapping of content that requires updating, content that requires updating and content that is to be deleted. This doesn't actually change any data, it just creates the data model to be used elsewhere.
        /// </summary>
        /// <param name="forceUpdate">Whether to force update content that doesn't appear to have changed</param>
        /// <param name="bypassSummarySkipRequested">When true the caller has asked for the &quot;Full&quot; update path that fetches every detail but still hash-compares (no spurious writes).</param>
        /// <param name="manualTrigger">When true the import was triggered manually (e.g. from the Vacancies dashboard). The periodic-refresh safety net is suppressed for manual runs so the operator&apos;s mode selection is honoured exactly.</param>
        /// <returns>A model that contains all the mapped data</returns>
        public abstract Task<ContentCrudData<T, INewContent>> CreateCrudContentMapAsync(ContentUpdateResult contentUpdateResult, bool forceUpdate = false, CancellationToken cancellationToken = default, bool bypassSummarySkipRequested = false, bool manualTrigger = false);

        /// <summary>
        /// This takes the mapping and inserts any new content into the index
        /// </summary>
        /// <param name="crudData">The mapping</param>
        /// <param name="messages">The collection of messages to append to</param>
        public async virtual Task CreateNewContentAsync(ContentCrudData<T, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default)
        {
            this.OnCreatingNewContent?.Invoke(this, new ContentCrudEventArgs<T>() { CrudData = crudData, Messages = messages });

            await messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"About to create {crudData.ContentToCreate.Count} new {contentName}s..."), logger, hubClientService);

            var result = await dataRepositoryService.CreateContent(crudData.ContentToCreate, cancellationToken);

            await messages.AddAndLiveLogAsync(result, logger, hubClientService);

            this.OnCreatedNewContent?.Invoke(this, new ContentCrudEventArgs<T>()
            {
                CrudData = crudData,
                Messages = messages
            });
        }

        /// <summary>
        /// This takes the mapping and updates any content that requires updating
        /// </summary>
        /// <param name="crudData">The mapping</param>
        /// <param name="messages">The collection of messages to append to</param>
        public abstract Task UpdateExistingContentAsync(ContentCrudData<T, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default);

        /// <summary>
        /// This takes the mapping and deletes any content marked for deletion
        /// </summary>
        /// <param name="crudData">The mapping</param>
        /// <param name="messages">The collection of messages to append to</param>
        public abstract Task DeleteExpiredContentAsync(ContentCrudData<T, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default);

        /// <summary>
        /// Given a list of content Ids, will delete them
        /// </summary>
        /// <param name="ids">The Ids to delete</param>
        /// <param name="messages">The messages to write to</param>
        public abstract Task DeleteExpiredContentIdsAsync(List<string> ids, List<AlertModel> messages, CancellationToken cancellationToken = default);

        /// <summary>
        /// This performs the insert, update and delete operations based on the data in the mapping
        /// </summary>
        /// <param name="crudData">The mapping</param>
        /// <returns>A result containing a list of messages</returns>
        public async virtual Task<ContentUpdateResult> PerformContentUpdateAsync(ContentCrudData<T, INewContent> crudData, CancellationToken cancellationToken = default)
        {
            var result = new ContentUpdateResult();

            if (crudData == null)
            {
                await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Danger, "CRUD Data was null! Aborting..."), logger, hubClientService);
                return result;
            }

            await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, "About to start the content update and synchronisation..."), logger, hubClientService);

            if (crudData.HasContentToCreate) // Create new content
            {
                result.CreateCount = crudData.ContentToCreate.Count;

                try
                {
                    await CreateNewContentAsync(crudData, result.Messages, cancellationToken);
                    result.HasChanges = true;
                }
                catch (Exception ex)
                {
                    result.HasErrors = true;
                    await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Danger, $"Error creating new {contentName} content - in PerformContentUpdate: {ex.Message}", exception: ex), logger, hubClientService);
                }
            }
            else
            {
                await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"No new {contentName} content was found to create..."), logger, hubClientService);
            }

            if (crudData.HasContentToUpdate) // Update existing content whose hash has changed
            {
                result.UpdateCount = crudData.ContentToUpdate.Count;

                try
                {
                    await UpdateExistingContentAsync(crudData, result.Messages, cancellationToken);
                    result.HasChanges = true;
                }
                catch (Exception ex)
                {
                    result.HasErrors = true;
                    await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Danger, $"Error updating new {contentName} content - in PerformContentUpdate: {ex.Message}", exception: ex), logger, hubClientService);
                }
            }
            else
            {
                await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"No existing {contentName} content required updating..."), logger, hubClientService);
            }

            if (crudData.HasContentToDelete) // Delete expired content
            {
                result.DeleteCount = crudData.ContentToDelete.Count;

                try
                {
                    await DeleteExpiredContentAsync(crudData, result.Messages, cancellationToken);
                    result.HasChanges = true;
                }
                catch (Exception ex)
                {
                    result.HasErrors = true;
                    await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Danger, $"Error deleting {contentName} content - in PerformContentUpdate: {ex.Message}", exception: ex), logger, hubClientService);
                }
            }
            else
            {
                await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"No existing {contentName} content required deleting..."), logger, hubClientService);
            }

            return result;
        }

        /// <summary>
        /// This creates the <see cref="ContentCrudData{T, N}"/> mapping and then calls <see cref="PerformContentUpdateAsync(ContentCrudData{T, INewContent})"/> which executes the CRUD operations
        /// </summary>
        /// <param name="forceUpdate">Whether to force update content whose hash hasn't changed (default is false)</param>
        /// <returns>A list of messages</returns>
        public virtual async Task RunImportAndUpdateContentAsync(ContentUpdateResult result, bool forceUpdate = false, CancellationToken cancellationToken = default, bool bypassSummarySkipRequested = false, bool manualTrigger = false)
        {
            await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"About to perform import and mapping of {contentName}s from {importConfig.DataSourceName} using {this.GetType().Name}..."), hubClientService: this.hubClientService);

            if (forceUpdate)
            {
                await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"Force update is on, so ALL {contentName}s will be updated!"), logger, hubClientService);
            }
            else if (bypassSummarySkipRequested)
            {
                await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"Full update requested — every {contentName} will be re-fetched from {importConfig.DataSourceName}, but only those whose content has actually changed will be rewritten."), logger, hubClientService);
            }

            var sw = new Stopwatch();
            sw.Start();

            var crudData = await CreateCrudContentMapAsync(result, forceUpdate, cancellationToken, bypassSummarySkipRequested, manualTrigger);

            sw.Stop();

            await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Success, $"Finished fetching {contentName} data from {importConfig.DataSourceName} and mapping in {sw.Elapsed} time."), logger, hubClientService);

            if (crudData == null)
            {
                await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Danger, $"There was an issue fetching and mapping the {contentName}s so abandoning the import..."), logger, hubClientService);
                return;
            }

            logger.LogInformation("Finished {name} import and mapping in {Elapsed} time.", this.contentName, sw.Elapsed);

            if (crudData != null)
            {
                try
                {
                    sw.Start();
                    var updateResult = await PerformContentUpdateAsync(crudData, cancellationToken);
                    result.UpdateCount = updateResult.UpdateCount;
                    result.CreateCount = updateResult.CreateCount;
                    result.DeleteCount = updateResult.DeleteCount;
                    result.HasChanges = updateResult.HasChanges;
                    result.Messages.AddRange(updateResult.Messages);
                    result.HasErrors = updateResult.HasErrors;
                    sw.Stop();

                    await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"Finished {contentName} import and sync from {importConfig.DataSourceName} using {this.GetType().Name} in {sw.Elapsed} time."), logger, hubClientService);
                }
                catch (Exception ex)
                {
                    result.HasErrors = true;
                    string error = $"Error performing content update of {contentName}s - {ex.Message}";
                    logger.LogError(ex, "Error performing content update of {contentName}", contentName);
                    await result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Danger, error), hubClientService: hubClientService);
                }
            }

            result.DateEnded = DateTime.Now;

            return;
        }

        /// <summary>
        /// Overide this method to compare new and old content based on their cryptographic hash
        /// </summary>
        /// <param name="currentContent">The current content</param>
        /// <param name="newContent">The new content from the external system</param>
        /// <returns>True if they are considered unchanged; otherwise false</returns>
        /// <remarks>
        /// Note that the hashing function serialises content to JSON using the registered <see cref="IHashCodeGenerator"/> 
        /// Therefore you can ignore properties from being hashed by adding the <see cref="System.Text.Json.Serialization.JsonIgnoreAttribute"/> to the property you wish to ignore (eg. dates or other volatile properties)
        /// </remarks>
        public abstract bool HasTheSameHash(T currentContent, INewContent newContent);

        /// <summary>
        /// Calls the external data source, retrieves all jobs and checks that there are a minimum of jobs
        /// </summary>
        /// <param name="contentUpdateResult">The result we're populating</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException">Thrown if minimum threshold not met</exception>
        protected async Task<List<N>> GetNewJobsWithSafetyCheckAsync(ContentUpdateResult contentUpdateResult, CancellationToken cancellationToken)
        {
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"About to retrieve all jobs from {importConfig.DataSourceName} using {externalDataService.GetType().Name}..."));

            var newJobDataResponse = await externalDataService.GetAllNewContentAsync(cancellationToken);

            contentUpdateResult.Messages.AddRange(newJobDataResponse.Alerts);

            if (!newJobDataResponse.HasData)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await hubClientService.LiveLogAsync(newJobDataResponse.Alerts, logger);

                int count = newJobDataResponse.Data?.Count ?? 0;

                if (count < importConfig.MinExpectedJobs)
                {
                    if (importConfig.AllowZeroJobs && newJobDataResponse.Alerts.Count == 0)
                    {
                        string message = $"The external jobs service ({externalDataService.GetType().Name}) returned {count} jobs, which is below the minimum threshold of {importConfig.MinExpectedJobs}. " +
                            "However, the configuration has been set to allow zero jobs and no errors were reported.";
                        await hubClientService.LiveLogAsync(new AlertModel(AlertType.Warning, message), logger);
                    }
                    else
                    {
                        string message = $"The external jobs service ({externalDataService.GetType().Name}) returned {count} jobs, which is below the minimum threshold of {importConfig.MinExpectedJobs}, " +
                            "indicating an issue with fetching jobs. Import will be stopped until problem resolved.";
                        await hubClientService.LiveLogAsync(new AlertModel(AlertType.Danger, message), logger);
                        await hubClientService.SendImportMessageAsync("Ph.Import Completed", cancellationToken);
                        throw new InvalidOperationException(message);
                    }
                }
            }

            // Data is already N. No cast required.
            return (newJobDataResponse.Data ?? []).Where(j => j is not null).ToList();
        }

        /// <summary>
        /// If config allows it, checks if the jobs have duplicates and if they do, just takes the first and logs the fact
        /// </summary>
        /// <param name="allNewJobs">The list of all new jobs from the ATS</param>
        /// <param name="keySelector">The group by selector (the ID used to check for duplicates)</param>
        /// <param name="systemName">The ATS system name</param>
        /// <param name="contentUpdateResult">The content result to add messages to</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>A de-duplicated list of jobs</returns>
        protected async Task<List<N>> DeDuplicateNewJobsIfConfiguredAsync(List<N> allNewJobs, Func<N, string> keySelector, string systemName, ContentUpdateResult contentUpdateResult, CancellationToken cancellationToken)
        {
            if (!importConfig.CheckForDuplicateJobs)
            {
                await hubClientService.SendInfoAlertAsync("Not checking for duplicate jobs as disabled in config", cancellationToken);
                return allNewJobs;
            }

            await hubClientService.SendInfoAlertAsync($"Checking for duplicate jobs as enabled in config for {importConfig.AtsProvider}", cancellationToken);

            // Dictionary: key -> first seen job
            var seen = new Dictionary<string, N>(StringComparer.OrdinalIgnoreCase);

            // Optional: track duplicate count per key so the warning message can say "count" without storing the whole group list.
            Dictionary<string, int>? dupCounts = null;

            foreach (var job in allNewJobs)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (job is null) continue;

                var key = keySelector(job);

                // Here we skip invalid keys.
                if (string.IsNullOrWhiteSpace(key))
                    continue;

                if (!seen.TryAdd(key, job))
                {
                    dupCounts ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                    // First duplicate => count should be 2 (original + this one)
                    if (!dupCounts.TryGetValue(key, out var count))
                    {
                        dupCounts[key] = 2;
                    }
                    else
                    {
                        dupCounts[key] = count + 1;
                    }

                    // Log per-duplicate
                    logger.LogWarning("{System} import: Duplicate job found for key {Key}: {Title}", systemName, key, job.Title);
                }
            }

            if (dupCounts is not null)
            {
                foreach (var kvp in dupCounts)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var key = kvp.Key;
                    var count = kvp.Value;

                    var message = $"{systemName} import: {importConfig.AtsProvider} returned {count} jobs with the same logical key '{key}'. Taking the first job and ignoring the rest.";

                    var alert = new AlertModel(AlertType.Warning, message);

                    await hubClientService.LiveLogAsync(alert, logger);
                    contentUpdateResult.Messages.Add(alert);
                }
            }

            // Keep first seen per key, preserve original order:
            // This preserves order explicitly.
            var result = new List<N>(seen.Count);

            var included = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var job in allNewJobs)
            {
                if (job is null) continue;

                var key = keySelector(job);
                if (string.IsNullOrWhiteSpace(key)) continue;

                if (included.Add(key) && seen.TryGetValue(key, out var first))
                {
                    result.Add(first);
                }
            }

            return result;
        }

        protected async Task<Dictionary<string, N>> BuildNewJobsByKeyAsync(List<N> allNewJobs, Func<N, string> keySelector, string systemName, ContentUpdateResult contentUpdateResult, CancellationToken cancellationToken)
        {
            var dict = new Dictionary<string, N>(StringComparer.OrdinalIgnoreCase);

            if (!importConfig.CheckForDuplicateJobs)
            {
                await hubClientService.SendInfoAlertAsync("Not checking for duplicate jobs as disabled in config", cancellationToken);

                foreach (var job in allNewJobs)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (job is null) continue;

                    var key = keySelector(job);
                    if (string.IsNullOrWhiteSpace(key)) continue;

                    dict.TryAdd(key, job); // keep first
                }

                return dict;
            }

            await hubClientService.SendInfoAlertAsync($"Checking for duplicate jobs as enabled in config for {importConfig.AtsProvider}", cancellationToken);

            Dictionary<string, int>? dupCounts = null;

            foreach (var job in allNewJobs)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (job is null) continue;

                var key = keySelector(job);
                if (string.IsNullOrWhiteSpace(key)) continue;

                if (!dict.TryAdd(key, job))
                {
                    dupCounts ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                    if (!dupCounts.TryGetValue(key, out var count))
                        dupCounts[key] = 2;
                    else
                        dupCounts[key] = count + 1;

                    logger.LogWarning("{System} import: Duplicate job found for key {Key}: {Title}", systemName, key, job.Title);
                }
            }

            if (dupCounts is not null)
            {
                foreach (var kvp in dupCounts)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var message = $"{systemName} import: {importConfig.AtsProvider} returned {kvp.Value} jobs with the same logical key '{kvp.Key}'. Taking the first job and ignoring the rest.";

                    var alert = new AlertModel(AlertType.Warning, message);
                    await hubClientService.LiveLogAsync(alert, logger);
                    contentUpdateResult.Messages.Add(alert);
                }
            }

            return dict;
        }

        /// <summary>
        /// Decides whether the next import must bypass the summary-skip optimization and fetch detail for every job.
        /// </summary>
        /// <remarks>
        /// Bypass is forced when:
        /// <list type="bullet">
        ///   <item><description><paramref name="bypassSummarySkipRequested"/> is set — the caller (typically the &quot;Full Update&quot; option on the dashboard) wants the full-fetch path, but hash-compare still gates writes.</description></item>
        ///   <item><description><paramref name="forceUpdate"/> is set (manual force from the dashboard) — every job is rewritten anyway.</description></item>
        ///   <item><description><see cref="ImportConfig.EnableFastImport"/> is false — the operational kill switch is active.</description></item>
        ///   <item><description>The external data service does not implement <see cref="IExternalDataWithSignals{N}"/> — there&apos;s nothing to skip against.</description></item>
        /// </list>
        /// For SCHEDULED imports (<paramref name="manualTrigger"/> = <c>false</c>) bypass is also forced when:
        /// <list type="bullet">
        ///   <item><description>No prior successful full-refresh exists, or the last one is older than <see cref="ImportConfig.FullRefreshInterval"/> — the periodic safety-net refresh.</description></item>
        ///   <item><description><see cref="ImportConfig.FullRefreshHourOfDay"/> is set and the most recent occurrence of that hour (server local time) is after the last successful full-refresh.</description></item>
        /// </list>
        /// For MANUAL imports the periodic-refresh and hour-of-day checks are skipped: the operator&apos;s mode
        /// selection is honoured exactly. If they selected Fast and no Fast-eligible signal source is registered,
        /// they still get the bypass — but they will not get a surprise 3-minute import just because the safety
        /// window happens to have elapsed. The scheduler is the sole owner of the periodic safety net.
        /// When bypass returns true, the import still hash-compares; jobs that didn&apos;t actually change are not written.
        /// </remarks>
        protected async Task<bool> ShouldBypassSummarySkipAsync(bool forceUpdate, CancellationToken cancellationToken, bool bypassSummarySkipRequested = false, bool manualTrigger = false)
        {
            if (bypassSummarySkipRequested || forceUpdate)
            {
                return true;
            }

            if (!importConfig.EnableFastImport)
            {
                return true;
            }

            if (externalDataService is not IExternalDataWithSignals<N>)
            {
                return true;
            }

            // Manual triggers bypass the periodic safety net entirely — what the operator picked is what runs.
            // The scheduler still gets the safety net via the !manualTrigger branch below. Drift prevention
            // (catching ATS updatedAt bugs) doesn&apos;t require *every* trigger to participate; the scheduler
            // running at its regular cadence is sufficient.
            if (manualTrigger)
            {
                return false;
            }

            if (importLogService is null)
            {
                // Without a log service we can&apos;t prove the refresh window hasn&apos;t elapsed; fall back to safe behaviour.
                return true;
            }

            cancellationToken.ThrowIfCancellationRequested();

            var lastFull = await importLogService.GetLastFullRefreshAtAsync();

            if (lastFull is null)
            {
                return true;
            }

            var lastFullUtc = lastFull.Value.ToUniversalTime();
            var nowUtc = DateTime.UtcNow;

            // Rolling-interval check.
            if ((nowUtc - lastFullUtc) > importConfig.FullRefreshInterval)
            {
                return true;
            }

            // Optional fixed-hour-of-day check (server local time). The "most recent occurrence" of the
            // configured hour is today at that hour if we&apos;re already past it, otherwise yesterday at that hour.
            // A run after the window forces a refresh exactly once per day; subsequent runs the same day skip.
            if (importConfig.FullRefreshHourOfDay is int hour && hour >= 0 && hour <= 23)
            {
                var nowLocal = nowUtc.ToLocalTime();
                var todayAtHourLocal = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, hour, 0, 0, DateTimeKind.Local);
                var mostRecentLocal = nowLocal >= todayAtHourLocal ? todayAtHourLocal : todayAtHourLocal.AddDays(-1);
                var mostRecentUtc = mostRecentLocal.ToUniversalTime();

                if (lastFullUtc < mostRecentUtc)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Fetches the ATS data needed to build a CRUD diff, applying the summary-skip optimization when supported.
        /// </summary>
        /// <param name="contentUpdateResult">The result we&apos;re populating.</param>
        /// <param name="currentJobs">The current storage-side jobs (already projected to id/hash/source-timestamp).</param>
        /// <param name="extractIdentifier">Function projecting a storage-side job to its ATS-side identifier (used as the dictionary key).</param>
        /// <param name="extractSourceUpdatedAt">Function projecting a storage-side job to its persisted <c>SourceUpdatedAt</c>.</param>
        /// <param name="forceUpdate">Whether the caller is forcing a full rewrite.</param>
        /// <param name="bypassSummarySkip">When true, fetches detail for every job regardless of summary signal. The caller decides this via <see cref="ShouldBypassSummarySkipAsync"/>.</param>
        /// <param name="sanitizeSummaryIdentifier">
        /// Optional projection from a raw ATS identifier (as it appears on a summary) to the canonical storage form
        /// (e.g. Azure Search keys are lowercased and stripped of unsafe characters). When supplied, both the
        /// <paramref name="currentJobs"/> dictionary keys and the <c>summary.Identifier</c> lookups are routed
        /// through it so the comparison happens in the same key-space. Returned <c>UnchangedIds</c> are in the
        /// sanitised form too, matching the storage-side key the diff loop expects.
        /// </param>
        /// <returns>The fetched job details and the set of identifiers (sanitised when <paramref name="sanitizeSummaryIdentifier"/> is supplied) that were skipped — present in summary, unchanged at source, not re-fetched.</returns>
        protected async Task<(List<N> NewJobs, HashSet<string> UnchangedIds)> FetchNewJobsWithSignalsAsync(
            ContentUpdateResult contentUpdateResult,
            IReadOnlyList<T> currentJobs,
            Func<T, string?> extractIdentifier,
            Func<T, DateTimeOffset?> extractSourceUpdatedAt,
            bool forceUpdate,
            bool bypassSummarySkip,
            CancellationToken cancellationToken,
            Func<string, string>? sanitizeSummaryIdentifier = null)
        {
            if (bypassSummarySkip || externalDataService is not IExternalDataWithSignals<N> signalled)
            {
                // Existing flow: fetch every detail; nothing is skipped.
                var newJobs = await GetNewJobsWithSafetyCheckAsync(contentUpdateResult, cancellationToken);
                return (newJobs, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
            }

            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"About to retrieve job summaries from {importConfig.DataSourceName} using {signalled.GetType().Name} (summary-skip enabled)..."), logger);

            var summariesResponse = await signalled.GetSummariesAsync(cancellationToken);
            contentUpdateResult.Messages.AddRange(summariesResponse.Alerts);
            var summaries = summariesResponse.Data ?? [];

            // Belt-and-braces: if the summary call surfaced any Danger alert (HTTP failure, OAuth refusal,
            // truncated body, etc.), abort before the diff loop. A successful-looking 200 with a partial
            // list would otherwise classify every missing job as "deleted" — the delete cap downstream
            // catches the worst of it, but the cap is a percentage and small tenants below
            // MaxDeleteAbsoluteFloor are exempt from it. Better to abort here and let the next run retry
            // than risk a partial-list mass delete.
            if (summariesResponse.Alerts.Any(a => a.AlertType == AlertType.Danger))
            {
                string message = $"Summary fetch from {importConfig.DataSourceName} reported one or more Danger alerts. Aborting to prevent a partial-list mass-delete.";
                await hubClientService.LiveLogAsync(new AlertModel(AlertType.Danger, message), logger);
                await hubClientService.SendImportMessageAsync("Ph.Import Completed", cancellationToken);
                throw new InvalidOperationException(message);
            }

            if (summaries.Count < importConfig.MinExpectedJobs)
            {
                if (importConfig.AllowZeroJobs && summariesResponse.Alerts.Count == 0)
                {
                    await hubClientService.LiveLogAsync(new AlertModel(AlertType.Warning, $"The summary service returned {summaries.Count} jobs, which is below the minimum threshold of {importConfig.MinExpectedJobs}; AllowZeroJobs is on, continuing."), logger);
                }
                else
                {
                    string message = $"The summary service returned {summaries.Count} jobs, which is below the minimum threshold of {importConfig.MinExpectedJobs}. Aborting to prevent accidental mass-delete.";
                    await hubClientService.LiveLogAsync(new AlertModel(AlertType.Danger, message), logger);
                    await hubClientService.SendImportMessageAsync("Ph.Import Completed", cancellationToken);
                    throw new InvalidOperationException(message);
                }
            }

            // Local helper so the same sanitisation rule is applied consistently to both sides of the comparison.
            // Without this, a raw summary id like "REQ 123" never matches the stored sanitised key "req123",
            // every job falls into idsNeedingDetail, and the optimization is silently bypassed (issue A).
            string Canonicalise(string id) => sanitizeSummaryIdentifier is null ? id : sanitizeSummaryIdentifier(id);

            // Index existing jobs by identifier so we can look up the stored SourceUpdatedAt cheaply.
            // Sanitise on the way in too — defensive in case extractIdentifier ever returns a raw value.
            var existingByIdentifier = new Dictionary<string, DateTimeOffset?>(currentJobs.Count, StringComparer.OrdinalIgnoreCase);
            foreach (var current in currentJobs)
            {
                if (current is null) continue;
                var id = extractIdentifier(current);
                if (string.IsNullOrWhiteSpace(id)) continue;
                existingByIdentifier[Canonicalise(id)] = extractSourceUpdatedAt(current);
            }

            // Use a HashSet (preserves uniqueness and acts as the requested-ids set for the partial-failure check below).
            var idsNeedingDetail = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var unchangedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var summary in summaries)
            {
                if (summary is null || string.IsNullOrWhiteSpace(summary.Identifier))
                {
                    continue;
                }

                var rawId = summary.Identifier;
                var canonicalId = Canonicalise(rawId);

                if (!existingByIdentifier.TryGetValue(canonicalId, out var storedSourceUpdatedAt))
                {
                    // New job — must fetch detail. Pass the raw id so the ATS service finds it on its side.
                    idsNeedingDetail.Add(rawId);
                    continue;
                }

                if (storedSourceUpdatedAt is null || summary.SourceUpdatedAt is null || storedSourceUpdatedAt.Value != summary.SourceUpdatedAt.Value)
                {
                    idsNeedingDetail.Add(rawId);
                    continue;
                }

                // Unchanged — skip the detail fetch. Use the canonical id so it matches the storage-side key
                // the diff loop will look up against.
                unchangedIds.Add(canonicalId);
            }

            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Summary returned {summaries.Count} jobs; {idsNeedingDetail.Count} require detail fetch, {unchangedIds.Count} are unchanged and will be skipped."), logger);

            List<N> details;
            if (idsNeedingDetail.Count == 0)
            {
                details = [];
            }
            else
            {
                var detailsResponse = await signalled.GetDetailsAsync(idsNeedingDetail, cancellationToken);
                contentUpdateResult.Messages.AddRange(detailsResponse.Alerts);
                details = (detailsResponse.Data ?? []).Where(j => j is not null).ToList();

                // Issue B guard: a transient detail-fetch failure must not be allowed to flow through, because
                // jobs whose detail we couldn&apos;t fetch end up in neither newJobsByKey nor unchangedIds, which
                // means the downstream diff loop would treat them as expired and queue them for deletion.
                //
                // Treat *any* shortfall with a Danger alert as fatal. A shortfall *without* an error is allowed
                // through — it represents jobs legitimately disappearing between the summary and detail calls
                // (e.g. unpublished mid-import), which the existing delete path is meant to handle.
                bool hasDangerAlert = detailsResponse.Alerts.Any(a => a.AlertType == AlertType.Danger);

                if (hasDangerAlert && details.Count < idsNeedingDetail.Count)
                {
                    string message = $"Detail fetch returned {details.Count} of {idsNeedingDetail.Count} requested {contentName}s and reported one or more errors. Aborting to prevent erroneous deletions.";
                    await hubClientService.LiveLogAsync(new AlertModel(AlertType.Danger, message), logger);
                    await hubClientService.SendImportMessageAsync("Ph.Import Completed", cancellationToken);
                    throw new InvalidOperationException(message);
                }
            }

            return (details, unchangedIds);
        }

        /// <summary>
        /// Applies the configured delete cap to a freshly-computed delete count and throws if exceeded.
        /// </summary>
        /// <remarks>
        /// Defends against scenarios where an ATS API returns a partial summary (silent pagination failure, transient
        /// outage, etc.) that would otherwise be interpreted as "all the missing jobs were deleted" and trigger a
        /// mass-delete. Returns silently when the cap is disabled (<see cref="ImportConfig.MaxDeletePercentageThreshold"/> is null),
        /// when the tenant has fewer than <see cref="ImportConfig.MaxDeleteAbsoluteFloor"/> jobs (percentage is too jumpy on
        /// small indexes), or when the proposed delete count is within the threshold. Note that <c>forceUpdate</c>
        /// does NOT bypass this check — force is about overriding hash compare, not about authorising mass deletes.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Thrown when the delete count exceeds the configured threshold.</exception>
        protected async Task EnforceDeleteCapAsync(int deleteCount, int currentJobsCount, ContentUpdateResult contentUpdateResult, CancellationToken cancellationToken)
        {
            if (importConfig.MaxDeletePercentageThreshold is not int threshold)
            {
                return;
            }

            if (currentJobsCount < importConfig.MaxDeleteAbsoluteFloor)
            {
                return;
            }

            if (deleteCount <= 0)
            {
                return;
            }

            // Integer arithmetic: avoid floating point and overflow on enormous indexes.
            int percent = (int)((long)deleteCount * 100L / currentJobsCount);

            if (percent > threshold)
            {
                string message = $"Aborting import: would delete {deleteCount} of {currentJobsCount} {contentName}s ({percent}%), which exceeds the configured delete-cap of {threshold}%. " +
                    $"This guard exists to prevent accidental mass-deletes from a partial summary or transient ATS API failure. " +
                    $"Investigate the ATS response, then either re-run after the issue clears or raise {nameof(ImportConfig.MaxDeletePercentageThreshold)} temporarily if the deletes are legitimate.";
                await hubClientService.LiveLogAsync(new AlertModel(AlertType.Danger, message), logger);
                contentUpdateResult.Messages.Add(new AlertModel(AlertType.Danger, message));
                await hubClientService.SendImportMessageAsync("Ph.Import Completed", cancellationToken);
                throw new InvalidOperationException(message);
            }
        }

        /// <summary>
        /// Used to generate lookups from the new content if the config is set to do so. This is useful for generating RAW lookups direct from the imported content rather than from the index.
        /// If the service isn't registered then this will just return an empty list and do nothing.
        /// </summary>
        /// <param name="newContent">The new job content</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>A list of alerts</returns>
        protected virtual async Task<List<AlertModel>> GenerateRawLookupsIfConfiguredAsync(IEnumerable<N> newContent, CancellationToken cancellationToken)
        {
            if (rawLookupGenerationService is null)
            {
                return [];
            }

            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Generating RAW lookups from {importConfig.DataSourceName} models using {rawLookupGenerationService.GetType().Name}..."), logger);

            return await rawLookupGenerationService.GenerateLookupsAsync(newContent, cancellationToken);
        }

        #region Events

        /// <summary>
        /// Raised after the CRUD mapping has completed
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<T>>? OnCreatingNewContent;

        /// <summary>
        /// Raised after the new content is created
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<T>>? OnCreatedNewContent;

        #endregion Events
    }
}
