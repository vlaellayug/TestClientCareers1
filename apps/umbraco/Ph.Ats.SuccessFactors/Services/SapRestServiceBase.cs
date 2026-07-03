using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.HttpRest;
using Ph.Ats.SuccessFactors.Models;
using Ph.BasePackage.Models;
using Ph.Rest;
using Ph.SignalR;
using Ph.SignalR.Hubs;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Base class for SAP REST services providing common pagination and data retrieval logic.
    /// </summary>
    /// <remarks>
    /// See https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/http-codes-errors-timeouts-and-access-limits?locale=en-US for error codes.
    /// </remarks>
    public abstract class SapRestServiceBase
    {
        protected readonly SuccessFactorsRestClient restClient;
        protected readonly SuccessFactorsConfig config;
        protected readonly IImportHubClientService hubClientService;
        protected readonly ILogger logger;

        protected const int MaxPageSize = 1000; // max page size for SF

        /// <summary>
        /// Nicely formatted JSON options for debugging payloads
        /// </summary>
        protected static readonly JsonSerializerOptions debugJsonOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        protected SapRestServiceBase(SuccessFactorsRestClient restClient, IOptions<SuccessFactorsConfig> config, IImportHubClientService hubClientService, ILogger logger)
        {
            this.restClient = restClient;
            this.config = config.Value;
            this.hubClientService = hubClientService;
            this.logger = logger;
        }

        /// <summary>
        /// Generic method to fetch a single page of data from SAP.
        /// </summary>
        /// <param name="endpoint">The OData endpoint to call</param>
        /// <param name="query">The query parameters to include</param>
        /// <param name="skiptoken">The skiptoken for pagination</param>
        protected async Task<ResponseWrapper<TResponse>> GetPageAsync<TResponse>(string endpoint, Dictionary<string, StringValues> query, string? skiptoken = null, CancellationToken cancellationToken = default)
            where TResponse : class
        {
            // Only log initial fetch to reduce noise
            if (string.IsNullOrEmpty(skiptoken))
            {
                await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Fetching {endpoint} data from SuccessFactors API..."));
            }

            // Clone to avoid side effects
            var requestQuery = new Dictionary<string, StringValues>(query);

            if (!string.IsNullOrEmpty(skiptoken))
            {
                requestQuery["$skiptoken"] = skiptoken;
            }

            var response = await restClient.Get<TResponse>(endpoint, requestQuery, cancellationToken: cancellationToken, includeJson: true);

            if (!response.Success)
            {
                await hubClientService.LiveLogAsync(new AlertModel(AlertType.Danger, $"Failed to fetch {endpoint}: {response.ErrorMessage}"));
            }

            return response;
        }

        /// <summary>
        /// Fetches a single item from the specified endpoint using the provided query parameters.
        /// </summary>
        /// <typeparam name="TItem">The item type to fetch</typeparam>
        /// <param name="endpoint">The endpoint name e.g. Candidate or JobRequisition</param>
        /// <param name="query">The OData query parameters</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>The item, or null if not found</returns>
        /// <exception cref="InvalidOperationException"></exception>
        protected async Task<TItem?> GetSingleAsync<TItem>(string endpoint, Dictionary<string, StringValues> query, CancellationToken cancellationToken = default)
        {
            var response = await GetPageAsync<SapODataResponse<TItem>>(endpoint, query, skiptoken: null, cancellationToken);

            if (!response.Success || response.Model == null)
            {
                var msg = $"Error fetching {endpoint}: {response.ErrorMessage}";
                await hubClientService.SendAlertAsync(new AlertModel(AlertType.Danger, msg), cancellationToken);
                throw new InvalidOperationException(msg);
            }

            return response.Model.Data.Results.FirstOrDefault();
        }

        /// <summary>
        /// Gets a single page of items from the specified endpoint using the provided query parameters.
        /// </summary>
        /// <typeparam name="TItem">The item type to fetch</typeparam>
        /// <param name="endpoint">The endpoint name e.g. Candidate or JobRequisition</param>
        /// <param name="query">The OData query parameters</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>A list of items</returns>
        /// <exception cref="InvalidOperationException">Thrown if the query was not successful</exception>
        protected async Task<List<TItem>> GetFirstPageAsync<TItem>(string endpoint, Dictionary<string, StringValues> query, CancellationToken cancellationToken = default)
        {
            var response = await GetPageAsync<SapODataResponse<TItem>>(endpoint, query, skiptoken: null, cancellationToken);

            if (!response.Success || response.Model == null)
            {
                var msg = $"Error fetching {endpoint}: {response.ErrorMessage}";
                await hubClientService.SendAlertAsync(new AlertModel(AlertType.Danger, msg), cancellationToken);
                throw new InvalidOperationException(msg);
            }

            return response.Model.Data.Results;
        }

        /// <summary>
        /// Generic engine to fetch ALL pages for a specific entity.
        /// </summary>
        /// <param name="endpoint">The OData endpoint to call</param>
        /// <param name="query">The query parameters to include</param>
        /// <param name="cancellationToken">Cancellation token</param>
        protected async Task<List<TItem>> GetAllPagesAsync<TResponse, TItem>(string endpoint, Dictionary<string, StringValues> query, CancellationToken cancellationToken)
            where TResponse : class, ISapODataResponse<TItem>
        {
            var allItems = new List<TItem>();
            string? currentSkipToken = null;
            int pageCount = 0;

            logger.LogInformation("SuccessFactors: Starting full sync for {Endpoint}", endpoint);

            do
            {
                cancellationToken.ThrowIfCancellationRequested();

                var response = await GetPageAsync<TResponse>(endpoint, query, currentSkipToken, cancellationToken);

                // Fail Fast Strategy
                if (!response.Success || response.Model == null)
                {
                    var errorMsg = $"Error fetching {endpoint} page {pageCount + 1}: {response.ErrorMessage}";
                    await hubClientService.SendAlertAsync(new AlertModel(AlertType.Danger, errorMsg), cancellationToken);
                    throw new InvalidOperationException(errorMsg);
                }

                var sapData = response.Model.Data;

                if (sapData.Results != null && sapData.Results.Count > 0)
                {
                    allItems.AddRange(sapData.Results);
                    pageCount++;
                }

                currentSkipToken = GetSkipTokenFromUrl(sapData.NextUrl);

            } while (!string.IsNullOrEmpty(currentSkipToken));

            logger.LogInformation("SuccessFactors: Completed {Endpoint} sync. Total: {Count} in {Pages} pages.", endpoint, allItems.Count, pageCount);

            // Final success alert
            await hubClientService.SendAlertAsync(new AlertModel(AlertType.Success, $"Completed {endpoint} fetch. Total: {allItems.Count}"), cancellationToken);

            return allItems;
        }

        protected Task<List<TItem>> GetAllPagesAsync<TItem>(string endpoint, Dictionary<string, StringValues> query, CancellationToken cancellationToken)
            => GetAllPagesAsync<SapODataResponse<TItem>, TItem>(endpoint, query, cancellationToken);

        /// <summary>
        /// Gets a single entity by its key (id) eg. Candidate('12345')
        /// </summary>
        /// <typeparam name="T">The type to fetch</typeparam>
        /// <param name="endpoint">The endpoint</param>
        /// <param name="key">The primary key (id)</param>
        /// <param name="query"></param>
        /// <param name="cancellationToken"></param>
        /// <returns>The item or null if not found</returns>
        /// <exception cref="InvalidOperationException"></exception>
        protected async Task<T?> GetByKeyAsync<T>(string endpoint, string key, Dictionary<string, StringValues> query, CancellationToken cancellationToken = default) where T : class
        {
            if (string.IsNullOrEmpty(endpoint))
            {
                throw new ArgumentException("Endpoint cannot be null or empty", nameof(endpoint));
            }

            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("Key cannot be null or empty", nameof(key));
            }

            var endpointWithKey = $"{endpoint}({FormatODataKey(key)})";

            var response = await GetPageAsync<SapODataSingleResponse<T>>(endpointWithKey, query, skiptoken: null, cancellationToken);

            if (!response.Success || response.Model == null)
            {
                var msg = $"Error fetching {endpointWithKey}: {response.ErrorMessage}";
                await hubClientService.SendAlertAsync(new AlertModel(AlertType.Danger, msg), cancellationToken);
                throw new InvalidOperationException(msg);
            }

            return response.Model.Data;
        }

        /// <summary>
        /// Gets the pagination next page token from the URL
        /// </summary>
        /// <param name="url">The URL to extract it from</param>
        /// <returns>The token or null</returns>
        private static string? GetSkipTokenFromUrl(string? url)
        {
            if (string.IsNullOrEmpty(url)) return null;
            var uri = new Uri(url);
            var queryDict = QueryHelpers.ParseQuery(uri.Query);
            return queryDict.TryGetValue("$skiptoken", out var vals) ? vals.ToString() : null;
        }

        protected static string FormatODataKey(string key)
        {
            // If the key is numeric, use Int64 literal with L (common in SF)
            if (long.TryParse(key, out var n))
                return $"{n}L";

            // Otherwise treat as string literal
            return $"'{key.Replace("'", "''")}'";
        }

        protected static string EscapeODataString(string value) => value.Replace("'", "''");
    }
}