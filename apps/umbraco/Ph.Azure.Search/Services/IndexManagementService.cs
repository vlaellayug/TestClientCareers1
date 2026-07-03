using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using Azure.Search.Documents.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Extensions;

namespace Ph.Azure.Search.Services
{
    /// <summary>
    /// Manages creation and updating of Azure Search indexes
    /// </summary>
    public sealed class IndexManagementService : IIndexManagementService
    {
        private readonly AzureSearchConfig config;
        private readonly AzureKeyCredential adminCredential;
        private readonly IImportHubClientService hubClientService;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IOptions<FeaturesConfig> featuresConfig;
        private SearchIndexClient? _adminClient;
        private SearchClient? _searchClient;
        private static TextWeights? _textWeights;


        public IndexManagementService(IOptions<AzureSearchConfig> azureConfigOptions, IImportHubClientService hubClientService, IWebHostEnvironment webHostEnvironment, IOptions<FeaturesConfig> featuresConfig)
        {
            this.config = azureConfigOptions.Value ?? throw new ArgumentNullException(nameof(azureConfigOptions));
            this.adminCredential = new AzureKeyCredential(config.AdminApiKey);
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.webHostEnvironment = webHostEnvironment ?? throw new ArgumentNullException(nameof(webHostEnvironment));
            this.featuresConfig = featuresConfig;
        }

        private SearchIndexClient GetAdminClient()
        {
            _adminClient ??= new SearchIndexClient(config.SearchServiceEndPoint, adminCredential);
            return _adminClient;
        }

        private SearchClient GetSearchClient()
        {
            _searchClient ??= new SearchClient(config.SearchServiceEndPoint, config.IndexName, adminCredential);
            return _searchClient;
        }

        /// <summary>
        /// Gets the current index name
        /// </summary>
        /// <returns>The name of the configured index</returns>
        public string GetIndexName() => this.config.IndexName;

        /// <summary>
        /// Gets the configured search service endpoint URL
        /// </summary>
        /// <returns>A URL</returns>
        public string GetServiceEndpoint() => this.config.SearchServiceEndPoint.ToString();

        /// <summary>
        /// Updates the index definition or, if it doesn't exist, creates it. This can cause downtime.
        /// </summary>
        /// <param name="allowIndexDowntime">Whether we can afford for the index to go down whilst being updated (the default is false)</param>
        /// <param name="onlyIfUnchanged">When true will throw an exception if the index hasn't changed</param>
        /// <param name="deleteFirst">Whether to completely delete the index and all contents before modifying it</param>
        /// <returns>A response</returns>
        public async Task<Response<SearchIndex>> CreateOrUpdateIndexAsync(bool allowIndexDowntime = false, bool onlyIfUnchanged = false, bool deleteFirst = false)
        {
            var adminClient = GetAdminClient();

            await hubClientService.SendInfoAlertAsync($"About to create or update the index {config.IndexName} with params: allow downtime: {allowIndexDowntime}, only if unchanged: {onlyIfUnchanged}, delete first: {deleteFirst}");

            // Add synonym map
            var map = await CreateSynonymnMap(SearchConstants.DefaultSynonymMapName, config.SynonymMapPath);

            if (map != null)
            {
                await adminClient.CreateOrUpdateSynonymMapAsync(map);
            }

            if (deleteFirst)
            {
                await adminClient.DeleteIndexAsync(config.IndexName);
            }

            var fieldBuilder = new FieldBuilder();
            var searchFields = fieldBuilder.Build(typeof(AzureJob));

            var definition = new SearchIndex(config.IndexName, searchFields);

            // Add scoring profiles

            var profile = await CreateDefaultScoringProfile(SearchConstants.DefaultScoringProfileName);
            definition.ScoringProfiles.Add(profile);

            // Add distance scoring profile, if configured

            if (config.UseDistanceScoring)
            {
                profile = await CreateDistanceScoringProfile(SearchConstants.DistanceScoringProfileName);
                definition.ScoringProfiles.Add(profile);
            }

            // Add suggester, if configured

            if (featuresConfig.Value.SearchAutoComplete)
            {
                var suggester = CreateSearchSuggester(SearchConstants.DefaultSuggesterName);
                definition.Suggesters.Add(suggester);
            }

            var response = await adminClient.CreateOrUpdateIndexAsync(definition, allowIndexDowntime, onlyIfUnchanged);

            return response;
        }

        /// <summary>
        /// Gets the currently configured index definition
        /// </summary>
        /// <returns>The current index</returns>
        public Task<Response<SearchIndex>> GetIndex()
        {
            var adminClient = GetAdminClient();
            return adminClient.GetIndexAsync(config.IndexName);
        }

        /// <summary>
        /// Gets the statistics for the currently configured index definition
        /// </summary>
        /// <returns>The current index stats</returns>
        public Task<Response<SearchIndexStatistics>> GetIndexStatistics()
        {
            var adminClient = GetAdminClient();
            return adminClient.GetIndexStatisticsAsync(config.IndexName);
        }

        /// <summary>
        /// Creates a scoring profile that helps boost certain fields in relevance when searched
        /// </summary>
        /// <param name="profileName">The name to assign the profile</param>
        /// <returns>The profile</returns>
        /// <remarks>
        /// See https://docs.microsoft.com/en-us/azure/search/index-add-scoring-profiles
        /// </remarks>
        private async Task<ScoringProfile> CreateDefaultScoringProfile(string profileName)
        {
            // We first add "freshness" that boosts jobs added in last 7 days

            var freshness = new FreshnessScoringFunction(nameof(AzureJob.DisplayDate), 2, new FreshnessScoringParameters(TimeSpan.FromDays(7)));

            // Then we add the field weights which boost the importance of search fields

            var profile = new ScoringProfile(profileName)
            {
                TextWeights = GetScoringTextWeights()
            };

            profile.Functions.Add(freshness);

            await hubClientService.SendSuccessAlertAsync($"Adding default scoring profile called: {profileName}");

            return profile;
        }

        /// <summary>
        /// Can be used to create a scoring profile for boosting by distance
        /// </summary>
        /// <param name="profileName">The name of the profile</param>
        /// <returns></returns>
        private async Task<ScoringProfile> CreateDistanceScoringProfile(string profileName)
        {
            var profile = new ScoringProfile(profileName)
            {
                TextWeights = GetScoringTextWeights()
            };

            // This allows us to order by the AzureJob.PrimaryLocationPoint lat/lng based on the candidate's selected lat/lng

            var distanceScoringFunction = new DistanceScoringFunction(nameof(AzureJob.PrimaryLocationPoint), 2000, new DistanceScoringParameters(SearchConstants.CurrentLocationParameter, 50))
            {
                Interpolation = ScoringFunctionInterpolation.Quadratic
            };

            profile.Functions.Add(distanceScoringFunction);

            await hubClientService.SendSuccessAlertAsync($"Adding distance scoring profile called: {profileName}");

            return profile;
        }

        /// <summary>
        /// Gets the weights for scoring text search matches
        /// </summary>
        /// <returns>A dictionary of weighted searchable fields</returns>
        private static TextWeights GetScoringTextWeights()
        {
            _textWeights ??= new TextWeights(new Dictionary<string, double>()
            {
                { nameof(AzureJob.Title), 25 },
                { nameof(AzureJob.Reference), 50 },
                { nameof(AzureJob.AdditionalText), 6 },
                { nameof(AzureJob.Description), 3 },
                { nameof(AzureJob.AdditionalDescription1), 1 },
                { nameof(AzureJob.Summary), 4 },
            });

            return _textWeights;
        }

        /// <summary>
        /// Creates an autocomplete suggester based on title with the given name
        /// </summary>
        /// <returns>The new suggester</returns>
        /// <remarks>
        /// See https://docs.microsoft.com/en-us/azure/search/index-add-suggesters
        /// </remarks>
        private static SearchSuggester CreateSearchSuggester(string name)
        {
            return new SearchSuggester(name, [nameof(AzureJobBase.Title)]);
        }

        /// <summary>
        /// Uploads jobs in batches to Azure Search index
        /// </summary>
        /// <param name="jobVacancies">The jobs to upload</param>
        /// <returns>A response</returns>
        /// <exception cref="ArgumentNullException"></exception>
        public async Task<List<Response<IndexDocumentsResult>>> UploadDocumentsBatchedAsync(IEnumerable<AzureJob> jobVacancies, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(jobVacancies);

            await hubClientService.SendInfoAlertAsync($"Started batch upload of job documents to index {config.IndexName}...", cancellationToken);

            var responses = new List<Response<IndexDocumentsResult>>();

            var groupedJobs = jobVacancies.Chunk(config.BatchSize);

            foreach (var group in groupedJobs)
            {
                var response = await this.UploadDocumentsAsync(group, cancellationToken);
                responses.Add(response);
            }

            return responses;
        }

        /// <summary>
        /// Deletes documents from the Azure Index
        /// </summary>
        /// <param name="ids">The primary IDs of the documents to delete</param>
        /// <param name="options">Options</param>
        /// <returns>Responses</returns>
        public async Task<Response<IndexDocumentsResult>> DeleteDocumentsFromIndex(IEnumerable<string> ids, IndexDocumentsOptions? options = null, CancellationToken cancellationToken = default)
        {
            var searchclient = GetSearchClient();

            await hubClientService.SendInfoAlertAsync($"About to batch delete documents from index {config.IndexName}", cancellationToken);

            return await searchclient.DeleteDocumentsAsync(nameof(AzureJob.Id), ids, options, cancellationToken);
        }

        /// <summary>
        /// Gets a list of all index names in the current Azure Search Instance
        /// </summary>
        public async Task<IEnumerable<string>> GetAllIndexNames()
        {
            var adminClient = GetAdminClient();
            var results = adminClient.GetIndexNamesAsync();

            return await results.ToArrayAsync();
        }

        /// <summary>
        /// Gets statistics about the Index
        /// </summary>
        public async Task<Response<SearchServiceStatistics>> GetServiceStats()
        {
            var adminClient = GetAdminClient();
            var results = await adminClient.GetServiceStatisticsAsync();

            return results;
        }

        private async Task<Response<IndexDocumentsResult>> UploadDocumentsAsync(IEnumerable<AzureJob> jobVacancies, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(jobVacancies);

            var uploads = jobVacancies.Select(x => IndexDocumentsAction.Upload(x)).ToArray();

            await hubClientService.SendInfoAlertAsync($"About to batch upload {uploads.Length} documents to index {config.IndexName}", cancellationToken);

            IndexDocumentsBatch<AzureJob> batch = IndexDocumentsBatch.Create(uploads);

            var searchclient = GetSearchClient();

            var result = await searchclient.IndexDocumentsAsync(batch, cancellationToken: cancellationToken);

            await hubClientService.SendInfoAlertAsync("Finished indexing batch of documents", cancellationToken);

            return result;
        }

        /// <summary>
        /// Sends a batch of <see cref="IndexDocumentsAction.Merge{T}"/> actions whose payload is a minimal
        /// <see cref="AzureJobTimestampPatch"/>. Merge only updates the fields included on the patch, so this
        /// is safe to call against existing documents without disturbing any other indexed field.
        /// </summary>
        public async Task<List<Response<IndexDocumentsResult>>> MergeTimestampPatchesBatchedAsync(IEnumerable<AzureJobTimestampPatch> patches, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(patches);

            var responses = new List<Response<IndexDocumentsResult>>();
            var groupedPatches = patches.Chunk(config.BatchSize);

            await hubClientService.SendInfoAlertAsync($"Started batch merge of timestamp-only patches to index {config.IndexName}...", cancellationToken);

            foreach (var group in groupedPatches)
            {
                var actions = group.Select(p => IndexDocumentsAction.Merge(p)).ToArray();
                var batch = IndexDocumentsBatch.Create(actions);

                var searchclient = GetSearchClient();
                var response = await searchclient.IndexDocumentsAsync(batch, cancellationToken: cancellationToken);
                responses.Add(response);
            }

            return responses;
        }

        private async Task<SynonymMap?> CreateSynonymnMap(string name, string relativeFilePath)
        {
            var filePath = webHostEnvironment.MapPathContentRoot(relativeFilePath);

            if (!File.Exists(filePath))
            {
                await hubClientService.SendWarningAlertAsync($"Could not find an Synonym Map called {name} at location {relativeFilePath}");
                return null;
            }

            var synonyms = File.ReadAllText(filePath);

            SynonymMap map = new(name, synonyms);

            await hubClientService.SendSuccessAlertAsync($"Created synonym map called {name} from file at path {filePath}");

            return map;
        }
    }
}