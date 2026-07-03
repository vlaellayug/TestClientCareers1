using Microsoft.Extensions.Primitives;
using Ph.Ats.Greenhouse.HttpRest;
using Ph.Ats.Greenhouse.Models;
using Ph.Rest;

namespace Ph.Ats.Greenhouse.Services
{
    /// <summary>
    /// Used to get Greenhouse JobBoard "lookup" lists, usually used by application forms
    /// </summary>
    /// <remarks>
    /// These can be paginated and with an optional search term filter
    /// See https://developers.greenhouse.io/job-board.html#educations
    /// </remarks>
    public sealed class GreenhouseListService
    {
        private readonly JobBoardRestClient restClient;

        public GreenhouseListService(JobBoardRestClient restClient)
        {
            this.restClient = restClient;
        }

        // =================================================================
        // 1. Degrees
        // =================================================================

        /// <summary>
        /// Retrieves a paginated list of education degrees, optionally filtered by a search term.
        /// This method serves as a convenience wrapper for the generic lookup retrieval.
        /// </summary>
        /// <param name="page">The page number to retrieve. Defaults to 1.</param>
        /// <param name="term">An optional search term to filter the degrees.</param>
        /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ResponseWrapper{LookupResponse}"/>
        /// with the education degrees data.</returns>
        public async Task<ResponseWrapper<LookupResponse>> GetEducationDegrees(int page = 1, string? term = null, CancellationToken cancellationToken = default)
        {
            // Delegate the actual retrieval to the generic GetLookupPage method,
            // specifying the specific endpoint for education degrees.
            return await GetLookupPage("education/degrees", page, term, cancellationToken);
        }

        /// <summary>
        /// Gets all degrees
        /// </summary>
        /// <param name="term">Optional search term</param>
        /// <returns>A list of <see cref="LookupItem"/></returns>
        public async Task<List<LookupItem>> GetAllEducationDegrees(string? term = null, CancellationToken cancellationToken = default)
        {
            return await FetchAllLookupItems(page => GetEducationDegrees(page, term, cancellationToken), "Education Degrees");
        }

        // =================================================================
        // 2. Disciplines
        // =================================================================


        /// <summary>
        /// Gets all disciplines
        /// </summary>
        /// <param name="term">Optional search term</param>
        /// <returns>A list of <see cref="LookupItem"/></returns>
        public async Task<ResponseWrapper<LookupResponse>> GetEducationDisciplines(int page = 1, string? term = null, CancellationToken cancellationToken = default)
        {
            return await GetLookupPage("education/disciplines", page, term, cancellationToken);
        }

        public async Task<List<LookupItem>> GetAllEducationDisciplines(string? term = null, CancellationToken cancellationToken = default)
        {
            return await FetchAllLookupItems(page => GetEducationDisciplines(page, term, cancellationToken), "Education Disciplines");
        }

        // =================================================================
        // 3. Schools
        // =================================================================

        public async Task<ResponseWrapper<LookupResponse>> GetEducationSchools(int page = 1, string? term = null, CancellationToken cancellationToken = default)
        {
            return await GetLookupPage("education/schools", page, term, cancellationToken);
        }

        /// <summary>
        /// Gets all schools
        /// </summary>
        /// <param name="term">Optional search term</param>
        /// <returns>A list of <see cref="LookupItem"/></returns>
        public async Task<List<LookupItem>> GetAllEducationSchools(string? term = null, CancellationToken cancellationToken = default)
        {
            return await FetchAllLookupItems(page => GetEducationSchools(page, term, cancellationToken), "Education Schools", maxParallelPageRequests: 6);
        }

        #region Helper Methods

        /// <summary>
        /// Helper to perform the basic GET request for any lookup endpoint.
        /// </summary>
        private async Task<ResponseWrapper<LookupResponse>> GetLookupPage(string endpoint, int page, string? term, CancellationToken ct)
        {
            var qs = new Dictionary<string, StringValues>
            {
                { "page", page.ToString() }
            };

            // Ideally, we only add the key if the value is present to keep the URL clean
            if (!string.IsNullOrWhiteSpace(term))
            {
                qs.Add("term", term);
            }

            var result = await restClient.Get<LookupResponse>(endpoint, qs, cancellationToken: ct);

            return result;
        }

        /// <summary>
        /// Handles the logic of looping through pages until total_count is reached.
        /// </summary>
        /// <param name="getPageFunc">Function to get a specific page of data from API</param>
        /// <param name="contextForErrors">The function type</param>
        /// <param name="maxParallelPageRequests">Maximum number of parallel page requests to make (defaults to 1)</param>
        private static async Task<List<LookupItem>> FetchAllLookupItems(Func<int, Task<ResponseWrapper<LookupResponse>>> getPageFunc, string contextForErrors, int maxParallelPageRequests = 1)
        {
            if (maxParallelPageRequests < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxParallelPageRequests), "Must be >= 1");
            }

            if (maxParallelPageRequests > 8)
            {
                maxParallelPageRequests = 8; // Cap to avoid overwhelming the API
            }

            var allItems = new List<LookupItem>();

            // 1. Get the first page to discover total_count & page size
            const int firstPageNumber = 1;
            var firstResponse = await getPageFunc(firstPageNumber);

            if (!firstResponse.Success || firstResponse.Model == null)
            {
                throw new HttpRequestException(
                    $"Failed to retrieve {contextForErrors} (Page {firstPageNumber}). " +
                    $"Status: {firstResponse.StatusCode}. Reason: {firstResponse.ErrorMessage}");
            }

            var firstModel = firstResponse.Model;
            var firstItems = firstModel.Items ?? [];

            if (firstItems.Count > 0)
            {
                allItems.AddRange(firstItems);
            }

            var totalCount = firstModel.Meta.TotalCount;
            var pageSize = firstItems.Count;

            // No more pages, or we couldn't infer page size
            if (pageSize == 0 || allItems.Count >= totalCount)
            {
                return allItems;
            }

            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            // If there's only one page, we're done
            if (totalPages <= 1)
            {
                return allItems;
            }

            // 2. Fetch pages 2..N with bounded parallelism
            var pagesToFetch = Enumerable.Range(2, totalPages - 1);

            using var semaphore = new SemaphoreSlim(maxParallelPageRequests);

            var tasks = pagesToFetch.Select(async pageNumber =>
            {
                await semaphore.WaitAsync().ConfigureAwait(false);
                try
                {
                    var response = await getPageFunc(pageNumber).ConfigureAwait(false);

                    if (!response.Success || response.Model == null)
                    {
                        throw new HttpRequestException($"Failed to retrieve {contextForErrors} (Page {pageNumber}). Status: {response.StatusCode}. Reason: {response.ErrorMessage}");
                    }

                    var model = response.Model;
                    var items = model.Items ?? [];

                    return items;
                }
                finally
                {
                    semaphore.Release();
                }
            });

            var pageResults = await Task.WhenAll(tasks).ConfigureAwait(false);

            foreach (var pageItems in pageResults)
            {
                if (pageItems != null && pageItems.Count > 0)
                {
                    allItems.AddRange(pageItems);
                }
            }

            return allItems;
        }

        #endregion Helper Methods
    }
}