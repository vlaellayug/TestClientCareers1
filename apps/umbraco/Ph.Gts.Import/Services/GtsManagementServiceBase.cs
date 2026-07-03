using Google.Cloud.Talent.V4;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Gts.Api.Extensions;
using Ph.Import.Core;
using Ph.Import.Core.Extensions;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.SignalR;
using Ph.SignalR.Hubs;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// The service responsible for synchronising content between the ATS <see cref="INewContent"/> and GTS Index storing <see cref="Job"/>
    /// </summary>
    /// <remarks>
    /// Also see <see cref="ManagementServiceBase{T, N}"/>
    /// </remarks>
    public class GtsManagementServiceBase<N> : ManagementServiceBase<Job, N> where N : class, INewContent
    {
        public GtsManagementServiceBase(IDataRespositoryService<Job> dataRepositoryService, IContentMapperService<Job, N> contentMapperService, IExternalDataService<N> externalDataService,
            IOptions<ImportConfig> importConfig, ILogger<ManagementServiceBase<Job, N>> logger, IImportHubClientService hubClientService, IHashCodeGenerator hashCodeGenerator, ICacheManagementService<Job> cacheManagementService)
            : base(dataRepositoryService, contentMapperService, externalDataService, importConfig, logger, hubClientService, hashCodeGenerator, cacheManagementService)
        {
        }

        /// <summary>
        /// Creates a new GTS job vacancy model from the passed in ATS vacancy
        /// </summary>
        /// <param name="content">The ATS content</param>
        /// <param name="alerts">Collection of alerts that can be added to</param>
        /// <returns>A GTS job vacancy model</returns>
        public override async Task<Job?> CreateContentFromAsync(N content, List<AlertModel> alerts, CancellationToken cancellationToken = default)
        {
            try
            {
                OnContentItemCreating?.Invoke(this, new ContentCreatingEventArgs
                {
                    ContentModel = content
                });

                var newContent = new Job();
                newContent.AddOrUpdateHash(content.GetUniqueHashCode(this.hashCodeGenerator));

                // No cast needed now
                await contentMapperService.UpdateContentWithAsync(newContent, content, alerts);

                OnContentItemCreated?.Invoke(this, new ContentCreatedEventArgs<Job>
                {
                    ContentCreated = newContent,
                    ContentModel = content
                });

                return newContent;
            }
            catch (Exception ex)
            {
                logger.LogError(ex,"Error creating job content for {Title} ({Identifier}) during import from {DataSourceName}", content.Title, content.Identifier, importConfig.DataSourceName);

                var alert = new AlertModel(AlertType.Danger, $"Error creating job: {content.Title} ({content.Identifier})");
                alerts.Add(alert);
                await hubClientService.SendAlertAsync(alert, cancellationToken);

                return null;
            }
        }

        /// <summary>
        /// Creates a mapping of content that requires updating, content that requires updating and content that is to be deleted.
        /// This implementation uses a high-performance dictionary-based approach to "diff" the new and current content in a single pass.
        /// </summary>
        /// <param name="forceUpdate">Whether to force update content that doesn't appear to have changed</param>
        /// <returns>A model that contains all the mapped data</returns>
        public override async Task<ContentCrudData<Job, INewContent>> CreateCrudContentMapAsync(ContentUpdateResult contentUpdateResult, bool forceUpdate = false, CancellationToken cancellationToken = default, bool bypassSummarySkipRequested = false, bool manualTrigger = false)
        {
            var crudData = new ContentCrudData<Job, INewContent>
            {
                ForceUpdate = forceUpdate
            };

            // Get all jobs from External Source (ATS) and check for no content
            var allNewJobs = await GetNewJobsWithSafetyCheckAsync(contentUpdateResult, cancellationToken);

            var newJobs = await DeDuplicateNewJobsIfConfiguredAsync(allNewJobs, j => j.Identifier, "GTS", contentUpdateResult, cancellationToken);

            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Fetched {allNewJobs.Count} new jobs from {importConfig.DataSourceName} (after de-duplicating by Identifier: {newJobs.Count} unique jobs)."), logger);

            // Get all current jobs from Destination (GTS)
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"About to retrieve the current jobs from GTS Index using {dataRepositoryService.GetType().Name}..."));

            var currentJobs = await dataRepositoryService.GetAllContentForComparison(cancellationToken);

            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Fetched {currentJobs.Count} existing jobs from GTS Index..."), logger);

            // Build dictionary of current jobs: key = OriginalId() (maps to ATS Identifier)
            var currentJobsDict = new Dictionary<string, Job>(StringComparer.OrdinalIgnoreCase);
            foreach (var job in currentJobs)
            {
                if (job is null) continue;
                var key = job.OriginalId();
                if (string.IsNullOrWhiteSpace(key)) continue;

                currentJobsDict.TryAdd(key, job); // keep first
            }

            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, "Comparing new and existing jobs..."), logger);

            // Compare & build CRUD lists
            foreach (var newJob in newJobs)
            {
                if (currentJobsDict.TryGetValue(newJob.Identifier, out var currentJob))
                {
                    // JOB EXISTS
                    if (forceUpdate || !HasTheSameHash(currentJob, newJob))
                    {
                        var jobToUpdate = await CreateContentFromAsync(newJob, contentUpdateResult.Messages, cancellationToken);
                        if (jobToUpdate != null && !string.IsNullOrEmpty(jobToUpdate.RequisitionId))
                        {
                            // Preserve GTS resource name
                            jobToUpdate.JobName = currentJob.JobName;

                            crudData.ContentToUpdate.Add(
                                new ContentMap<Job, INewContent>(currentJob, newJob, true)
                                {
                                    ContentToUpdate = jobToUpdate
                                });
                        }
                    }

                    // Mark this as "accounted for"
                    currentJobsDict.Remove(currentJob.OriginalId());
                }
                else
                {
                    // NEW JOB
                    var jobToCreate = await CreateContentFromAsync(newJob, contentUpdateResult.Messages, cancellationToken);
                    if (jobToCreate != null && !string.IsNullOrEmpty(jobToCreate.RequisitionId))
                    {
                        crudData.ContentToCreate.Add(jobToCreate);
                    }
                }
            }

            // Jobs to delete: anything not seen in the new feed
            crudData.ContentToDelete.AddRange(currentJobsDict.Values);

            // Safety: abort if the proposed delete count exceeds the configured cap. See
            // ImportConfig.MaxDeletePercentageThreshold.
            await EnforceDeleteCapAsync(crudData.ContentToDelete.Count, currentJobs.Count, contentUpdateResult, cancellationToken);

            // Log final counts
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Found {crudData.ContentToUpdate.Count} jobs that require updating."),logger);
            await hubClientService.LiveLogAsync( new AlertModel(AlertType.Info, $"Found {crudData.ContentToCreate.Count} new jobs to create."), logger);
            await hubClientService.LiveLogAsync( new AlertModel(AlertType.Info, $"Found {crudData.ContentToDelete.Count} jobs that will be deleted."), logger);

            OnContentCrudDataCreated?.Invoke(this, new ContentCrudEventArgs<Job> { CrudData = crudData });

            return crudData;
        }

        /// <summary>
        /// This takes the mapping and updates any content that requires updating
        /// </summary>
        /// <param name="crudData">The mapping</param>
        /// <param name="messages">The collection of messages to append to</param>
        public override async Task UpdateExistingContentAsync(ContentCrudData<Job, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default)
        {
            this.OnUpdatingContent?.Invoke(this, new ContentCrudEventArgs<Job>() { CrudData = crudData, Messages = messages });

            var jobs = crudData.ContentToUpdate.Where(x => x.RequiresUpdating).Select(x => x.ContentToUpdate).ToList();

            // Run cache deletions in parallel
            var cacheDeleteTasks = jobs.Select(job => cacheManagementService.DeleteCachedContentAsync(job.RequisitionId, cancellationToken));

            var deleteResults = await Task.WhenAll(cacheDeleteTasks);
            int cachedCount = deleteResults.Count(deleted => deleted);

            await messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"Deleted {cachedCount} jobs from cache..."), logger, hubClientService);

            await messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"About to update {jobs.Count} existing jobs..."), logger, hubClientService);

            var result = await dataRepositoryService.UpdateContent(jobs, cancellationToken);

            await messages.AddAndLiveLogAsync(result, logger, hubClientService);

            this.OnUpdatedContent?.Invoke(this, new ContentCrudEventArgs<Job>() { CrudData = crudData, Messages = messages });
        }

        /// <summary>
        /// This takes the mapping and deletes any content marked for deletion
        /// </summary>
        /// <param name="crudData">The mapping</param>
        /// <param name="messages">The collection of messages to append to</param>
        public override async Task DeleteExpiredContentAsync(ContentCrudData<Job, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default)
        {
            this.OnDeletingContent?.Invoke(this, new ContentCrudEventArgs<Job>()
            {
                CrudData = crudData,
                Messages = messages
            });

            await messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"About to delete {crudData.ContentToDelete.Count} existing jobs..."), logger, hubClientService);

            // Deleting from GTS requires the full 'Name' (resource path)
            var idsToDeleteFromGts = crudData.ContentToDelete.Select(x => x.Name).ToList();
            var result = await dataRepositoryService.DeleteContent(idsToDeleteFromGts, cancellationToken);

            // Deleting from cache requires the 'RequisitionId' (external ID)
            await hubClientService.SendInfoAlertAsync("Removing jobs that have been deleted from disk cache", cancellationToken);

            // Run cache deletions in parallel
            var idsToDeleteFromDiskCache = crudData.ContentToDelete.Select(x => x.RequisitionId);
            var cacheDeleteTasks = idsToDeleteFromDiskCache.Select(jobId => cacheManagementService.DeleteCachedContentAsync(jobId, cancellationToken));

            await Task.WhenAll(cacheDeleteTasks);

            await messages.AddAndLiveLogAsync(result, logger, hubClientService);

            this.OnDeletedContent?.Invoke(this, new ContentCrudEventArgs<Job>()
            {
                CrudData = crudData,
                Messages = messages
            });
        }

        public override Task DeleteExpiredContentIdsAsync(List<string> ids, List<AlertModel> messages, CancellationToken cancellationToken = default)
        {
            // Note: If you implement this, 'ids' will likely be 'RequisitionId's.
            // You may need to fetch the full 'Job' objects from GTS first to get their 'Name'  property before you can call dataRepositoryService.DeleteContent.
            throw new NotImplementedException();
        }

        /// <summary>
        /// Overide this method to compare new and old content based on their cryptographic hash
        /// </summary>
        /// <param name="currentContent">The current GTS job content</param>
        /// <param name="newContent">The new job content from the ATS</param>
        /// <returns>True if they are considered unchanged; otherwise false</returns>
        public override bool HasTheSameHash(Job currentContent, INewContent newContent)
        {
            if (currentContent == null || newContent == null)
            {
                return false;
            }

            string vacancyJobHash = newContent.GetUniqueHashCode(this.hashCodeGenerator);

            var currentHash = currentContent.Hash();

            return vacancyJobHash.Equals(currentHash, StringComparison.OrdinalIgnoreCase);
        }

        #region Events

        /// <summary>
        /// Raised before a new content item is created
        /// </summary>
        public event EventHandler<ContentCreatingEventArgs>? OnContentItemCreating;

        /// <summary>
        /// Raised after a new content item has been created
        /// </summary>
        public event EventHandler<ContentCreatedEventArgs<Job>>? OnContentItemCreated;

        /// <summary>
        /// Raised before the CRUD mapping is created
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<Job>>? OnContentCrudDataCreated;

        /// <summary>
        /// Raised before existing content list is deleted
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<Job>>? OnDeletingContent;

        /// <summary>
        /// Raised after existing content list is deleted
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<Job>>? OnDeletedContent;

        /// <summary>
        /// Raised before existing content list is updated
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<Job>>? OnUpdatingContent;

        /// <summary>
        /// Raised after existing content list has been updated
        /// </summary>
        public event EventHandler<ContentCrudEventArgs<Job>>? OnUpdatedContent;

        #endregion Events
    }
}