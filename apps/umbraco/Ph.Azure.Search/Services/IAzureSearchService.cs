using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Ph.BasePackage.Core;
using Ph.Jobs.Contracts;

namespace Ph.Azure.Search.Services
{
    /// <summary>
    /// Represents a service for searching Azure index
    /// </summary>
    public interface IAzureSearchService
    {
        /// <summary>
        /// Gets all jobs from the search service
        /// </summary>
        /// <typeparam name="T">The model type to return</typeparam>
        /// <param name="options">The search options</param>
        /// <param name="maxJobs">A hard-limit on the number of jobs returned</param>
        /// <param name="ct">The optional cancellation token</param>
        /// <returns>A list of jobs</returns>
        Task<List<T>> GetAllJobsAsync<T>(SearchOptions options, int? maxJobs = null, CancellationToken cancellationToken = default) where T : AzureJobBase;

        /// <summary>
        /// Gets a single vacancy by it's primary key in the index (normally ID)
        /// </summary>
        /// <typeparam name="T">The model type to return</typeparam>
        /// <param name="id">The identifier</param>
        /// <param name="options">The document options (fields to return)</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A single job</returns>
        Task<T?> GetVacancyByIdAsync<T>(string id, GetDocumentOptions? options = null, CancellationToken cancellationToken = default) where T : AzureJobBase;

        /// <summary>
        /// Gets multiple vacancies by their ID keys async
        /// </summary>
        /// <typeparam name="T">The model type to return</typeparam>
        /// <param name="ids">The document IDs</param>
        /// <param name="options">The document options (fields to return)</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A list of matching vacancies</returns>
        IAsyncEnumerable<T> GetMultipleVacanciesByIdAsync<T>(IEnumerable<string> ids, GetDocumentOptions? options = null, CancellationToken cancellationToken = default) where T : AzureJobBase;

        /// <summary>
        /// Performs an async search of the Azure Index
        /// </summary>
        /// <typeparam name="T">The model type to return</typeparam>
        /// <param name="search">The search term(s)</param>
        /// <param name="options">The search options</param>
        /// <param name="useCache">When true uses a micro optimisation to get first page of results</param>
        /// <param name="spellCheck">Whether to use the spell check feature - this must be enabled in appSettings</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>The matching results</returns>
        Task<SearchResults<T>> SearchAsync<T>(string search, SearchOptions? options = null, bool useCache = false, bool spellCheck = false, CancellationToken cancellationToken = default) where T : AzureJobBase;

        /// <summary>
        /// Gets vacancies similar to the current vacancy
        /// </summary>
        /// <param name="id">The ID of the vacancy you wish to find similarities to</param>
        /// <param name="maxResults">The max results to return</param>
        /// <param name="culture">The optional culture</param>
        /// <param name="fieldsToSearch">The fields to search</param>
        /// <param name="selectFields">The fields to select when returning results</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns></returns>
        Task<IEnumerable<AzureJobResult>> GetSimilarVacanciesAsync(string id, int maxResults = 5, string? culture = null, string fieldsToSearch = "Title,Description,AdditionalText", string? selectFields = null, ILatLng? location = null, int? radius = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Provides search auto-complete
        /// </summary>
        /// <param name="term">The term to autocomplete</param>
        /// <param name="mode">The mode</param>
        /// <param name="size">The max results to return</param>
        /// <param name="fuzzy">Whether to use fuzzy matching</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A list of results</returns>
        Task<AutocompleteResults> AutoCompleteAsync(string term, AutocompleteMode mode = AutocompleteMode.OneTermWithContext, int size = 5, bool fuzzy = false, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the raw JSON response for a job
        /// </summary>
        /// <param name="id">The job key</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>Raw JSON</returns>
        Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the configuration
        /// </summary>
        AzureSearchConfig GetConfig();

        /// <summary>
        /// Gets facet results for specified fields to show filter value counts
        /// </summary>
        /// <param name="facetFields">List of field names to facet on</param>
        /// <param name="filter">Optional OData filter to apply before faceting</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>Dictionary of field names to facet results with counts</returns>
        Task<IDictionary<string, IList<FacetResult>>> GetFacetsAsync(IEnumerable<string> facetFields, string? filter = null, CancellationToken ct = default);
    }
}