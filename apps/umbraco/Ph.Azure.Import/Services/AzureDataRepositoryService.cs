using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Microsoft.Extensions.Logging;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Models;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// This service interacts with the Azure Search index to retrive and update jobs
    /// </summary>
    public sealed class AzureDataRepositoryService : IDataRespositoryService<AzureJob>, IAzureTimestampRefresher
    {
        private readonly IAzureSearchService azureSearchService;
        private readonly IIndexManagementService indexManagementService;
        private readonly ILogger<AzureDataRepositoryService> logger;
        private readonly IImportHubClientService hubClientService;
        private readonly SearchStateService searchState;

        public AzureDataRepositoryService(IAzureSearchService azureSearchService, IIndexManagementService indexManagementService, ILogger<AzureDataRepositoryService> logger, IImportHubClientService hubClientService, SearchStateService searchState)
        {
            this.azureSearchService = azureSearchService ?? throw new ArgumentNullException(nameof(azureSearchService));
            this.indexManagementService = indexManagementService ?? throw new ArgumentNullException(nameof(indexManagementService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.searchState = searchState;
        }

        /// <summary>
        /// This is called by the other methods to get all the jobs in the index
        /// </summary>
        /// <param name="options">The options which determines which fields are returned and other configuration information</param>
        /// <returns>A list of Azure Jobs</returns>
        private async Task<List<AzureJob>> GetAllJobsInIndex(SearchOptions options, CancellationToken cancellationToken = default)
        {
            if (searchState.IsThrottled)
            {
                throw new InvalidOperationException("Cannot fetch all jobs at current time as the Index is being throttled. Try again later...");
            }

            string fieldsList = "ALL fields in index";

            options ??= new SearchOptions()
            {
                QueryType = SearchQueryType.Simple
            };

            // Add fields if specified
            if (options.Select != null && options.Select.Any())
            {
                fieldsList = string.Join(", ", options.Select);
            }

            // We need to ensure we have an order by, as Azure requires this for paging through results deterministically

            // Check if the caller already added a sort on the Id field (asc or desc)
            // We use a case-insensitive check because "id" and "Id" are treated the same
            bool hasIdSort = options.OrderBy.Any(x => x.Contains(nameof(AzureJob.Id), StringComparison.OrdinalIgnoreCase));

            if (!hasIdSort)
            {
                // Only add if not present. 
                // If they added "Id desc", that is fine—it's still deterministic, so we don't need to interfere.
                options.OrderBy.Add($"{nameof(AzureJob.Id)} asc");
            }

            var config = this.azureSearchService.GetConfig();

            await hubClientService.SendInfoAlertAsync($"About to fetch all existing jobs from Azure index {config.IndexName} ({fieldsList})...", cancellationToken);

            var response = await this.azureSearchService.SearchAsync<AzureJob>("*", options, cancellationToken: cancellationToken);

            await hubClientService.SendInfoAlertAsync($"Found {response.TotalCount} jobs in {config.IndexName} index...", cancellationToken);

            var results = response.GetResultsAsync();

            var vacancies = await results.Select(x => x.Document).ToListAsync(cancellationToken: cancellationToken);

            await hubClientService.SendSuccessAlertAsync($"Fetched {vacancies.Count} jobs from Azure index.", cancellationToken);

            return vacancies;
        }

        public async Task<List<AzureJob>> GetAllContent(CancellationToken cancellationToken = default)
        {
            var options = new SearchOptions()
            {
                QueryType = SearchQueryType.Simple
            };

            foreach (var name in AzureJobResult.FieldNames)
            {
                options.Select.Add(name);
            }

            // The lookup generator reads back from the index after import to derive label maps
            // for filter UI; it needs the multilingual collection to materialise per-culture lookup
            // labels (see AzureLookupGenerationServiceBase.GenerateLocalizedLookupsAsync).
            options.Select.Add(nameof(AzureJobResult.LocalizedFields));

            return await GetAllJobsInIndex(options, cancellationToken);
        }

        /// <summary>
        /// Gets all jobs with just their ID and hash, for comparison reasons.
        /// </summary>
        public async Task<List<AzureJob>> GetAllContentForComparison(CancellationToken cancellationToken = default)
        {
            var options = new SearchOptions()
            {
                QueryType = SearchQueryType.Simple
            };

            options.Select.Add(nameof(AzureJob.Id));
            options.Select.Add(nameof(AzureJob.Hash));
            options.Select.Add(nameof(AzureJob.SourceUpdatedAt));

            return await GetAllJobsInIndex(options, cancellationToken);
        }

        /// <summary>
        /// This updates or inserts the given job details into the search index
        /// </summary>
        /// <param name="jobs">The jobs to insert or update</param>
        /// <returns>An alert with the status</returns>
        public async Task<AlertModel> UpdateContent(List<AzureJob> jobs, CancellationToken cancellationToken = default)
        {
            if (searchState.IsThrottled)
            {
                throw new InvalidOperationException("Cannot update jobs at current time as the Index is being throttled. Try again later...");
            }

            string indexName = indexManagementService.GetIndexName();

            var batchResponses = await indexManagementService.UploadDocumentsBatchedAsync(jobs, cancellationToken: cancellationToken);

            logger.LogInformation("Azure: About to batch update / create {Count} jobs in index {Index}...", jobs.Count, indexName);
            await hubClientService.SendInfoAlertAsync($"About to batch update / create {jobs.Count} jobs in Azure index {indexName}...", cancellationToken);

            int errors = 0;

            foreach (var response in batchResponses)
            {
                foreach (var result in response.Value.Results.Where(x => !x.Succeeded))
                {
                    logger.LogWarning("Azure: Indexing Error: The {Key} returned {Status} {ErrorMessage} for index {Index}", result.Key, result.Status, result.ErrorMessage, indexName);
                    errors++;
                }
            }

            if (errors > 0)
            {
                return new AlertModel(AlertType.Danger, $"Attempted to add {jobs.Count} jobs to index in batches. There were {errors} errors recorded - check the logs for more details.");
            }
            else
            {
                return new AlertModel(AlertType.Success, $"Successfully created / updated {jobs.Count} jobs in Azure index");
            }
        }

        /// <summary>
        /// Inserts the new jobs. For azure this just calls <see cref="UpdateContent(List{AzureJob})"/> as inserting / updating are the same operation
        /// </summary>
        /// <param name="jobs">The jobs to add to the index</param>
        /// <returns></returns>
        public Task<AlertModel> CreateContent(List<AzureJob> jobs, CancellationToken cancellationToken = default)
        {
            return UpdateContent(jobs, cancellationToken);
        }

        /// <summary>
        /// Applies a batch of partial-update patches that touch ONLY the <see cref="AzureJob.SourceUpdatedAt"/>
        /// field on each existing document. Used by the summary-skip pipeline when a job&apos;s source timestamp
        /// has moved but its content hash hasn&apos;t: we refresh the stored signal so the next import doesn&apos;t
        /// re-fetch the unchanged job, but we do not rewrite any other field, publish any webhook, or invalidate
        /// any frontend cache. Documents that don&apos;t exist in the index are reported as errors and counted.
        /// </summary>
        public async Task<AlertModel> RefreshSourceTimestamps(List<AzureJobTimestampPatch> patches, CancellationToken cancellationToken = default)
        {
            if (searchState.IsThrottled)
            {
                throw new InvalidOperationException("Cannot update jobs at current time as the Index is being throttled. Try again later...");
            }

            if (patches.Count == 0)
            {
                return new AlertModel(AlertType.Info, "No timestamp patches to apply.");
            }

            string indexName = indexManagementService.GetIndexName();

            await hubClientService.SendInfoAlertAsync($"About to merge SourceUpdatedAt patches for {patches.Count} jobs into Azure index {indexName} (no content rewrite, no webhook)...", cancellationToken);

            var batchResponses = await indexManagementService.MergeTimestampPatchesBatchedAsync(patches, cancellationToken: cancellationToken);

            int errors = 0;

            foreach (var response in batchResponses)
            {
                foreach (var result in response.Value.Results.Where(x => !x.Succeeded))
                {
                    logger.LogWarning("Azure: Timestamp-merge error: {Key} returned {Status} {ErrorMessage} for index {Index}", result.Key, result.Status, result.ErrorMessage, indexName);
                    errors++;
                }
            }

            if (errors > 0)
            {
                return new AlertModel(AlertType.Danger, $"Attempted to merge timestamps for {patches.Count} jobs. {errors} errors recorded - check the logs.");
            }

            return new AlertModel(AlertType.Success, $"Refreshed SourceUpdatedAt for {patches.Count} jobs in Azure index (no content changes).");
        }

        /// <summary>
        /// This deletes the jobs with the given IDs. The ID is the "key" in the index.
        /// </summary>
        /// <param name="ids">The list of IDs to delete</param>
        /// <returns>An alert with the status</returns>
        public async Task<AlertModel> DeleteContent(List<string> ids, CancellationToken cancellationToken = default)
        {
            if (searchState.IsThrottled)
            {
                throw new InvalidOperationException("Cannot delete jobs at current time as the Index is being throttled. Try again later...");
            }

            string indexName = indexManagementService.GetIndexName();

            logger.LogInformation("About to delete {count} existing jobs from Azure index {Index}...", ids.Count, indexName);

            await hubClientService.SendAlertAsync(new AlertModel(AlertType.Info, $"About to delete {ids.Count} existing jobs from Azure index ({indexName})..."), cancellationToken);

            var response = await indexManagementService.DeleteDocumentsFromIndex(ids, cancellationToken: cancellationToken);

            int errors = 0;

            foreach (var result in response.Value.Results.Where(x => !x.Succeeded))
            {
                logger.LogWarning("Azure: Indexing Error: The {Key} returned {Status} {ErrorMessage} for index {Index}", result.Key, result.Status, result.ErrorMessage, indexName);
                errors++;
            }

            if (errors > 0)
            {
                return new AlertModel(AlertType.Danger, $"Attempted to delete documents from index. There were {errors} errors recorded - check the logs for more details.");
            }
            else
            {
                return new AlertModel(AlertType.Success, $"Succesfully deleted {ids.Count} documents from the index.");
            }
        }
    }
}
