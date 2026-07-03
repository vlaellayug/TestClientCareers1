using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Soap;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;
using Ph.SignalR.Hubs;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Base class for SOAP requests that interact with Workday.
    /// </summary>
    public abstract class SoapServiceBase
    {
        protected readonly ISoapClient soapClient;
        protected readonly ILogger logger;
        protected readonly WorkdayConfig config;
        protected readonly IImportHubClientService importHubClientService;
        protected readonly IWebHostEnvironment webHostEnvironment;
        public const int MaxPageSize = 999;   // absolute hard limit
        public const int DefaultPageSize = 500; // default page size for API calls
        private readonly bool hubLoggingEnabled;

        protected SoapServiceBase(ISoapClient soapClient, ILogger logger, IOptions<WorkdayConfig> config, IImportHubClientService importHubClientService, IWebHostEnvironment webHostEnvironment)
        {
            this.soapClient = soapClient ?? throw new ArgumentNullException(nameof(soapClient));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.config = config.Value ?? throw new ArgumentNullException(nameof(config));
            this.importHubClientService = importHubClientService ?? throw new ArgumentNullException(nameof(importHubClientService));
            this.webHostEnvironment = webHostEnvironment;
            hubLoggingEnabled = webHostEnvironment.IsDevelopment();
        }

        protected static Dictionary<string, string> CreatePagingParameters(int pageNum, int itemsPerPage)
        {
            if (pageNum < 1)
                throw new ArgumentOutOfRangeException(nameof(pageNum), "Page number must be greater than zero.");

            return new Dictionary<string, string>
            {
                ["Page"] = pageNum.ToString(),
                ["Count"] = itemsPerPage.ToString()
            };
        }

        /// <summary>
        /// Fetches paged data from the SOAP API and maps it to domain models.
        /// Recursively fetches additional pages when <paramref name="recurse"/> is true.
        /// </summary>
        protected async Task<List<TDomainModel>> FetchPagedDataAsync<TResponse, TDomainModel>(
            Func<TResponse, List<TDomainModel>> mapToDomainModel,
            Func<TResponse, IEnumerable<object>> getResponseDataItems,
            Func<TResponse, Response_Results_Base> getResponseResults,
            ServiceType serviceType,
            string requestXmlFile,
            string errorMessage,
            int pageNumber,
            int countPerPage,
            bool recurse = true,
            int maxIterations = 100,
            Dictionary<string, string>? additionalParameters = null,
            string? languageCode = null,
            CancellationToken ct = default)
            where TResponse : class
        {
            ct.ThrowIfCancellationRequested();

            var response = await FetchPagedDataInternalAsync<TResponse>(
                serviceType,
                requestXmlFile,
                errorMessage,
                pageNumber,
                countPerPage,
                additionalParameters,
                languageCode,
                ct);

            ct.ThrowIfCancellationRequested();

            var data = new List<TDomainModel>();
            var responseDataItems = getResponseDataItems(response);

            if (responseDataItems != null)
            {
                data.AddRange(mapToDomainModel(response));
            }

            var resultsInfo = getResponseResults(response);

            // Recursively fetch remaining pages
            if (recurse && resultsInfo != null && pageNumber < resultsInfo.Total_Pages)
            {
                if (maxIterations > 0)
                {
                    ct.ThrowIfCancellationRequested();

                    var nextPage = await FetchPagedDataAsync(
                        mapToDomainModel,
                        getResponseDataItems,
                        getResponseResults,
                        serviceType,
                        requestXmlFile,
                        errorMessage,
                        pageNumber + 1,
                        countPerPage,
                        recurse: true,
                        maxIterations: maxIterations - 1,
                        additionalParameters: additionalParameters,
                        languageCode: languageCode,
                        ct: ct);

                    data.AddRange(nextPage);
                }
                else
                {
                    logger.LogWarning("Workday max iterations reached while fetching data for {serviceType}. Stopping recursion.", serviceType);
                    await importHubClientService.SendWarningAlertAsync($"Workday max iterations reached while fetching data for {serviceType}. Stopping recursion.", ct);
                }
            }

            ct.ThrowIfCancellationRequested();

            if (hubLoggingEnabled)
            {
                await importHubClientService.SendSuccessAlertAsync($"Fetched {data.Count} {typeof(TDomainModel).Name} from {serviceType} for page {pageNumber} [Lang: {languageCode ?? "Default"}]", ct);
            }

            return data;
        }

        /// <summary>
        /// Fetches paged data from the SOAP API and returns the raw SOAP response.
        /// </summary>
        protected async Task<TResponse> FetchPagedDataAsResponseAsync<TResponse>(
            ServiceType serviceType,
            string requestXmlFile,
            string errorMessage,
            int pageNumber,
            int countPerPage,
            Dictionary<string, string>? additionalParameters = null,
            string? languageCode = null,
            CancellationToken ct = default)
            where TResponse : class
        {
            return await FetchPagedDataInternalAsync<TResponse>(
                serviceType,
                requestXmlFile,
                errorMessage,
                pageNumber,
                countPerPage,
                additionalParameters,
                languageCode,
                ct);
        }

        private async Task<TResponse> FetchPagedDataInternalAsync<TResponse>(
            ServiceType serviceType,
            string requestXmlFile,
            string errorMessage,
            int pageNumber,
            int countPerPage,
            Dictionary<string, string>? additionalParameters = null,
            string? languageCode = null,
            CancellationToken ct = default)
            where TResponse : class
        {
            if (countPerPage > MaxPageSize)
                throw new ArgumentOutOfRangeException(nameof(countPerPage), $"Count per page cannot exceed {MaxPageSize}.");

            if (countPerPage < 1)
                throw new ArgumentOutOfRangeException(nameof(countPerPage), "Count per page must be greater than zero.");

            ct.ThrowIfCancellationRequested();

            var parameters = CreatePagingParameters(pageNumber, countPerPage);

            if (additionalParameters != null)
            {
                foreach (var kvp in additionalParameters)
                    parameters.TryAdd(kvp.Key, kvp.Value);
            }

            var paramLog = string.Join(", ", parameters.Select(kvp => $"{kvp.Key}: {kvp.Value}"));

            if (hubLoggingEnabled)
            {
                await importHubClientService.SendInfoAlertAsync($"Requesting list of {typeof(TResponse).Name} from {serviceType} using XML {requestXmlFile} with params {paramLog} [Lang: {languageCode ?? "Default"}]", ct);
            }

            ct.ThrowIfCancellationRequested();

            // Pass the languageCode to the SoapClient
            var response = await soapClient.MakeRequestAsync<TResponse>(
                serviceType,
                requestXmlFile,
                parameters,
                languageCode,
                ct: ct);

            ct.ThrowIfCancellationRequested();

            if (!response.Success)
            {
                logger.LogError("Workday: Error fetching {errorMessage} ({model}) from Workday {serviceType} {languageCode} on page {page} using {xml}: {error}",
                    errorMessage, typeof(TResponse), serviceType, languageCode, pageNumber, requestXmlFile, response.Error);

                await importHubClientService.SendErrorAlertAsync($"Error fetching {errorMessage} from {serviceType} {languageCode} on page {pageNumber}: {response.Error}", cancellationToken: ct);

                throw new InvalidOperationException($"Error retrieving {errorMessage} from Workday {serviceType}: {response.Error}");
            }

            // Ensure Data is not null (SoapResponse.Data is nullable)
            return response.Data ?? throw new InvalidOperationException($"Workday response for {errorMessage} contained no data object.");
        }

        /// <summary>
        /// Determines if we should retry the request using the default language.
        /// Checks if we are currently using a specific language AND if the error matches the known Workday restriction fault.
        /// </summary>
        protected static bool ShouldRetryWithDefaultLanguage(Exception ex, string? currentLanguageCode)
        {
            // If we are already using the default language (null), do not retry (avoids infinite loops).
            if (string.IsNullOrEmpty(currentLanguageCode))
            {
                return false;
            }

            // Check for the specific SOAP Fault strings provided in your error logs
            // "SOAP-ENV:Server.processingError" is the generic code, 
            // "not authorized" (in various languages) is usually the detailed fault string for this specific restriction.
            return ex.Message.Contains("SOAP-ENV:Server.processingError", StringComparison.OrdinalIgnoreCase)
                || ex.Message.Contains("authorized", StringComparison.OrdinalIgnoreCase)
                || ex.Message.Contains("autorizada", StringComparison.OrdinalIgnoreCase); // Spanish specific check
        }
    }
}