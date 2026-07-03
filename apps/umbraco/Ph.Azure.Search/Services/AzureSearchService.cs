using System.Globalization;
using System.Runtime.CompilerServices;
using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Azure.Search.Models;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.Jobs.Contracts;
using Umbraco.Cms.Core.Cache;

namespace Ph.Azure.Search.Services
{
    /// <summary>
    /// The default implementation of the Azure Search service with consolidated resiliency patterns.
    /// </summary>
    public class AzureSearchService : IAzureSearchService
    {
        protected readonly AzureSearchConfig azureConfig;
        protected SearchClient searchClient;
        protected readonly AzureSearchRestService restService;
        protected readonly ILogger logger;
        protected readonly AppCaches appCaches;
        private readonly AzureSearchResilienceService resilience;
        private readonly bool _isIndexValid;

        public const int MaxPageSize = 1000;
        public const int DefaultSuggestionsNumber = 5;

        /// <summary>
        /// Whether <see cref="GetVacancyByIdAsync{T}"/> should validate the document key format before calling the search client.
        /// Mock subclasses override this to return <see langword="false"/> so synthetic ids can flow through.
        /// </summary>
        protected virtual bool ValidateDocumentKey => true;

        public AzureSearchService(IOptions<AzureSearchConfig> azureConfigOptions, ISearchClientFactory searchClientFactory, AzureSearchRestService restService, ILogger<AzureSearchService> logger, AppCaches appCaches, AzureSearchResilienceService resilience)
        {
            this.azureConfig = azureConfigOptions.Value ?? throw new ArgumentNullException(nameof(azureConfigOptions));
            this.restService = restService ?? throw new ArgumentNullException(nameof(restService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.appCaches = appCaches;
            this.resilience = resilience ?? throw new ArgumentNullException(nameof(resilience));
            this.searchClient = searchClientFactory.SearchClient;

            _isIndexValid = !string.IsNullOrEmpty(this.azureConfig.IndexName);
        }

        public virtual async Task<AutocompleteResults> AutoCompleteAsync(string term, AutocompleteMode mode = AutocompleteMode.OneTermWithContext, int size = DefaultSuggestionsNumber, bool fuzzy = false, CancellationToken ct = default)
        {
            size = Math.Clamp(size, 1, 20);

            var options = new AutocompleteOptions
            {
                Mode = mode,
                Size = size,
                UseFuzzyMatching = fuzzy
            };

            // Wrapped in resiliency to ensure autocomplete failures don't fly under the radar
            return await this.resilience.ExecuteAsync(async (token) =>
            {
                var response = await searchClient.AutocompleteAsync(term, SearchConstants.DefaultSuggesterName, options, cancellationToken: token).ConfigureAwait(false);
                return response.Value;
            }, "AutoCompleteAsync", externalCt: ct);
        }

        public virtual async Task<SearchResults<T>> SearchAsync<T>(string search, SearchOptions? options = null, bool useCache = false, bool spellCheck = false, CancellationToken ct = default)
            where T : AzureJobBase
        {
            ValidateIndex();
            ct.ThrowIfCancellationRequested();

            var so = PrepareSearchOptions(options, spellCheck);
            var cacheKey = BuildCacheKey(so);

            try
            {
                if (ShouldUseCache(search, so, useCache))
                {
                    // The cache delegate calls our resilient execution.
                    return await appCaches.RuntimeCache.GetCacheItemAsync("AzureSearch:" + cacheKey,
                        () => this.resilience.ExecuteAsync(async (token) =>
                        {
                            var response = await searchClient.SearchAsync<T>(search, so, cancellationToken: token);
                            await this.resilience.HandleThrottlingAsync(response.GetRawResponse(), token);
                            return response.Value;
                        }, "SearchAsync"),
                        minutes: 1);
                }
                else
                {
                    return await this.resilience.ExecuteAsync(async (token) =>
                    {
                        var response = await searchClient.SearchAsync<T>(search, so, cancellationToken: token);
                        await this.resilience.HandleThrottlingAsync(response.GetRawResponse(), token);
                        return response.Value;
                    }, "SearchAsync", externalCt: ct);
                }
            }
            catch (Exception ex) when (AzureSearchResilienceService.IsHandledSearchException(ex, ct))
            {
                // Graceful fallback for UI: return empty results on failure
                return EmptySearchResults<T>().Value;
            }
        }

        public virtual async Task<List<T>> GetAllJobsAsync<T>(SearchOptions options, int? maxJobs = null, CancellationToken ct = default) where T : AzureJobBase
        {
            ValidateIndex();
            ct.ThrowIfCancellationRequested();
                        
            if (maxJobs.HasValue && maxJobs.Value < MaxPageSize)
            {
                options.Size = maxJobs.Value;
            }

            options.MinimumCoverage = 100; // Require full index coverage
            if (!options.OrderBy.Any())
            {
                options.OrderBy.Add($"{nameof(AzureJob.DisplayDate)} desc");
            }

            logger.LogDebug("Azure Search: Get all Jobs Async called: {options}", options);

            // We wrap the *initial* search call. Iteration happens outside the lock/circuit logic
            // because streaming results can take longer than a standard HTTP timeout.
            SearchResults<T> searchResults;
            try
            {
                searchResults = await this.resilience.ExecuteAsync(async (token) =>
                {
                    var response = await searchClient.SearchAsync<T>("*", options, cancellationToken: token);
                    await this.resilience.HandleThrottlingAsync(response.GetRawResponse(), token);
                    return response.Value;
                }, "GetAllJobsAsync", externalCt: ct);
            }
            catch (Exception)
            {
                // If the initial request fails, rethrow so the caller knows.
                throw;
            }

            try
            {
                var capacity = Math.Min(maxJobs ?? 128, 128);
                var vacancies = new List<T>(capacity);

                await foreach (var result in searchResults.GetResultsAsync().WithCancellation(ct))
                {
                    vacancies.Add(result.Document);
                    if (maxJobs.HasValue && vacancies.Count >= maxJobs.Value) break;
                }

                return vacancies;
            }
            catch (RequestFailedException ex)
            {
                // Iteration failures (e.g. paging throttle)
                this.resilience.RegisterFailureAndMaybeOpenCircuit();
                await this.resilience.HandleThrottlingExceptionAsync(ex, ct);
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a single vacancy document by its unique identifier from the Azure Search index.
        /// This method includes resilience patterns and specific handling for document retrieval by ID.
        /// </summary>
        /// <typeparam name="T">
        /// The type of the document to retrieve, which must inherit from <see cref="AzureJobBase"/>.
        /// This ensures that the document conforms to the expected job structure.
        /// </typeparam>
        /// <param name="id">
        /// The unique identifier (key) of the document to retrieve from the Azure Search index.
        /// </param>
        /// <param name="options">
        /// Optional parameters for the document retrieval operation, such as specifying which fields to select.
        /// If not provided, all fields will be retrieved.
        /// </param>
        /// <param name="ct">
        /// A <see cref="CancellationToken"/> to observe while waiting for the task to complete.
        /// This allows the caller to cancel the operation if it's no longer needed.
        /// </param>
        /// <returns>
        /// The retrieved document of type <typeparamref name="T"/> if found, otherwise <see langword="null"/>.
        /// Returns <see langword="null"/> if the ID is invalid or the document cannot be retrieved.
        /// </returns>
        /// <exception cref="OperationCanceledException">
        /// Thrown if the <paramref name="ct"/> is cancelled during the operation.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown if the search client or index is not properly initialized via <see cref="ValidateIndex"/>.
        /// </exception>
        public virtual async Task<T?> GetVacancyByIdAsync<T>(string id, GetDocumentOptions? options = null, CancellationToken ct = default) where T : AzureJobBase
        {
            if (ValidateDocumentKey && !AzureDocumentHelper.IsValidAzureKey(id))
                return null;

            ct.ThrowIfCancellationRequested();

            ValidateIndex();

            try
            {
                return await this.resilience.ExecuteAsync(async (token) =>
                {
                    // Perform the actual document retrieval from Azure Search.
                    var response = await searchClient.GetDocumentAsync<T>(id, options, token);
                    return response.Value;
                }, "GetVacancyByIdAsync", timeoutOverride: TimeSpan.FromSeconds(3), externalCt: ct); // A shorter timeout (3 seconds) is used for direct ID lookups, as they should be fast.
            }
            // Catch specific exceptions that are considered "handled" (e.g., document not found, transient issues, or cancellation).
            catch (Exception ex) when (AzureSearchResilienceService.IsHandledSearchException(ex, ct))
            {
                // Log the exception at a debug level. This indicates that while an issue occurred,
                // it was anticipated and handled (e.g., by returning null), so it's not a critical error.
                logger.LogDebug(ex, "Could not retrieve document {id} from Azure index", id);
                return null;
            }
        }

        public virtual async IAsyncEnumerable<T> GetMultipleVacanciesByIdAsync<T>(IEnumerable<string> ids, GetDocumentOptions? documentOptions = null, [EnumeratorCancellation] CancellationToken ct = default)
            where T : AzureJobBase
        {
            ct.ThrowIfCancellationRequested();

            // Early exit if the collection of IDs is null.
            if (ids == null)
            {
                yield break;
            }

            // Fast fail if the circuit breaker indicates reduced service state.
            if (this.resilience.IsReduced)
            {
                logger.LogDebug("Azure Search: Get Multiple Vacancies cancelled as state is reduced.");
                yield break;
            }

            // Filter out any invalid Azure Search keys and materialize the list.
            var validIds = ids.Where(AzureDocumentHelper.IsValidAzureKey).ToList();
            
            // Early exit if no valid IDs remain after filtering.
            if (validIds.Count == 0)
            {
                yield break;
            }

            // Build the search options, applying a default minimum coverage if not already specified.
            var searchOptions = BuildMultipleVacancyOptions<T>(validIds, documentOptions);
            searchOptions.MinimumCoverage ??= this.resilience.MinCoverage;

            SearchResults<T> results;
            try
            {
                // Execute the search operation resiliently, handling retries and circuit breaking.
                results = await this.resilience.ExecuteAsync(async (token) =>
                {
                    // Perform the actual search query against Azure Search.
                    var response = await searchClient.SearchAsync<T>("*", searchOptions, cancellationToken: token);
                    
                    // Handle potential throttling responses from Azure Search.
                    await this.resilience.HandleThrottlingAsync(response.GetRawResponse(), token);
                    
                    return response.Value;
                }, "GetMultipleVacanciesByIdAsync", externalCt: ct);
            }
            catch (Exception)
            {
                // If the initial resilient fetch fails for any reason, yield no results.
                yield break;
            }

            // Asynchronously iterate through the search results and yield each document.
            await foreach (var result in results.GetResultsAsync().WithCancellation(ct))
            {
                yield return result.Document;
            }
        }

        public virtual async Task<IEnumerable<AzureJobResult>> GetSimilarVacanciesAsync(string id, int maxResults = 5, string? culture = null,
            string fieldsToSearch = "Title,Description,AdditionalText", string? selectFields = null, ILatLng? location = null, int? radius = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            var queryParams = new Dictionary<string, StringValues>
            {
                { "api-key", azureConfig.QueryApiKey },
                { "api-version", azureConfig.ApiVersion },
                { "searchFields",  fieldsToSearch },
                { "$select", selectFields ?? string.Join(",", AzureJobResult.FieldNames) },
                { "$top", maxResults.ToString(CultureInfo.InvariantCulture) },
                { "moreLikeThis", id }
            };

            if (this.resilience.MinCoverage is double cov)
                queryParams["minimumCoverage"] = cov.ToString(CultureInfo.InvariantCulture);

            try
            {
                return await this.resilience.ExecuteAsync(async (token) =>
                {
                    var response = await restService.Get<AzureRestResponse<AzureJobResult>>($"/indexes/{azureConfig.IndexName}/docs", queryParams, cancellationToken: token);

                    if (response.Success && response.Model != null)
                    {
                        return response.Model.Value.ToArray();
                    }

                    // If REST wrapper failed without throwing (soft failure), we treat it as an error
                    throw new RequestFailedException(response.ErrorMessage ?? $"Unknown REST error getting similar vacancies for {id}");
                }, "GetSimilarVacanciesAsync", externalCt: ct);
            }
            catch (Exception ex) when (AzureSearchResilienceService.IsHandledSearchException(ex, ct))
            {
                return [];
            }
        }

        public virtual async Task<string> GetJobJsonAsync(string id, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            ct.ThrowIfCancellationRequested();

            id = Uri.EscapeDataString(id);
            var queryParams = new Dictionary<string, StringValues>
            {
               { "api-key", azureConfig.QueryApiKey },
               { "api-version", azureConfig.ApiVersion }
            };

            try
            {
                return await this.resilience.ExecuteAsync(async (token) =>
                {
                    var response = await restService.Get<AzureJob>($"/indexes/{azureConfig.IndexName}/docs/{id}", queryParams, includeJson: true, cancellationToken: token);
                    if (response.Success)
                    {
                        return response.Json ?? string.Empty;
                    }
                    throw new RequestFailedException(response.ErrorMessage ?? $"JSON retrieval failed for {id}");
                }, "GetJobJsonAsync", externalCt: ct);
            }
            catch
            {
                return "{}";
            }
        }

        public virtual async Task<IDictionary<string, IList<FacetResult>>> GetFacetsAsync(IEnumerable<string> facetFields, string? filter = null, CancellationToken ct = default)
        {
            ValidateIndex();
            ct.ThrowIfCancellationRequested();

            var options = new SearchOptions
            {
                Filter = filter,
                Size = 0  // We only want facets, not document results
            };

            // Add facet fields
            foreach (var field in facetFields)
            {
                options.Facets.Add($"{field},count:1000");
            }

            return await this.resilience.ExecuteAsync(async (token) =>
            {
                var response = await searchClient.SearchAsync<AzureJobBase>("*", options, cancellationToken: token);
                await this.resilience.HandleThrottlingAsync(response.GetRawResponse(), token);
                return response.Value.Facets;
            }, "GetFacetsAsync", externalCt: ct);
        }

        public virtual AzureSearchConfig GetConfig() => this.azureConfig;

        protected static SearchOptions BuildMultipleVacancyOptions<T>(IEnumerable<string> ids, GetDocumentOptions? documentOptions) where T : AzureJobBase
        {
            string filter = string.Format("search.in({0}, '{1}', ',')", nameof(AzureJobBase.Id), string.Join(",", ids));

            var searchOptions = new SearchOptions()
            {
                QueryType = SearchQueryType.Simple,
                IncludeTotalCount = false,
                Filter = filter
            };

            if (documentOptions?.SelectedFields != null && documentOptions.SelectedFields.Count > 0)
            {
                foreach (var item in documentOptions.SelectedFields) searchOptions.Select.Add(item);
            }
            else
            {
                var fields = typeof(T) == typeof(AzureJobResult) ? AzureJobResult.FieldNames : AzureJobBase.FieldNames;
                foreach (var item in fields) searchOptions.Select.Add(item);
            }
            return searchOptions;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected virtual void ValidateIndex()
        {
            // Simple bool check is extremely fast
            if (!_isIndexValid) ThrowInvalidIndex();
        }

        protected static Lazy<SearchResults<T>> EmptySearchResults<T>() where T : AzureJobBase
        {
            return new Lazy<SearchResults<T>>(() => SearchModelFactory.SearchResults<T>([], 0, null, 0, null, null));
        }

        private static void ThrowInvalidIndex() => throw new InvalidOperationException("AzureSearch.IndexName is missing in config.");

        private SearchOptions PrepareSearchOptions(SearchOptions? options, bool spellCheck)
        {
            var so = options ?? new SearchOptions();
            so.MinimumCoverage ??= this.resilience.MinCoverage;

            if (spellCheck && azureConfig.EnableSpellCheck)
            {
                so.QuerySpeller = QuerySpellerType.Lexicon;
                so.QueryLanguage = azureConfig.SpellSpellCheckLanguage;
            }
            return so;
        }

        private static bool ShouldUseCache(string search, SearchOptions so, bool useCache)
        {
            return useCache &&
                   string.IsNullOrWhiteSpace(search) &&
                   so.Skip > -1 &&
                   so.Size is > 0 and < 50 &&
                   so.Skip < 500 &&
                   string.IsNullOrEmpty(so.Filter);
        }

        private static string BuildCacheKey(SearchOptions o)
        {
            var orderBy = o.OrderBy is { Count: > 0 } ? string.Join(",", o.OrderBy) : "";
            var select = o.Select is { Count: > 0 } ? string.Join(",", o.Select) : "";
            return $"{o.Skip}|{o.Size}|ob:{orderBy}|sel:{select}";
        }


    }
}
