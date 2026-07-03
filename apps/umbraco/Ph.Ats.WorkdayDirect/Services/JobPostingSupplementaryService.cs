using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Rest;
using Ph.Ats.WorkdayDirect.Rest.Models.Report.JobPostingSupplementary;
using Ph.SignalR.Hubs;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Gets any supplementary job posting data from a custom RaaS
    /// </summary>
    public sealed class JobPostingSupplementaryService : IJobPostingSupplementaryService
    {
        private readonly IWorkdayRestClient restClient;
        private readonly WorkdayConfig config;
        private readonly IImportHubClientService importHubClientService;
        private readonly IMemoryCache memoryCache;
        private readonly SemaphoreSlim _cacheLock = new(1, 1);

        private const string CacheKeyPrefix = "Happydance:Workday.JobPostingSupplementaryReport";

        public JobPostingSupplementaryService(IWorkdayRestClient restClient, IOptions<WorkdayConfig> config, IImportHubClientService importHubClientService, IMemoryCache memoryCache)
        {
            this.restClient = restClient;
            this.config = config.Value;
            this.importHubClientService = importHubClientService;
            this.memoryCache = memoryCache;
        }

        /// <summary>
        /// Gets the suplementary job posting data from the custom RaaS
        /// </summary>
        /// <param name="languageCode">The language code</param>
        /// <param name="useCache">Whether to use cache</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>A report</returns>
        /// <exception cref="Exception"></exception>
        public async Task<JobPostingSupplementaryReport> GetReportAsync(string? languageCode = null, bool useCache = false, CancellationToken cancellationToken = default)
        {
            // No-op when no supplementary RaaS report is configured. Returning an empty report
            // means callers naturally skip enrichment without needing config-aware branching.
            if (config.Endpoints.Raas.JobPostingSupplementaryReport is null || config.Endpoints.JobPostingSupplementaryReportEndpoint is null)
            {
                return new JobPostingSupplementaryReport();
            }

            string cacheKey = $"{CacheKeyPrefix}:{languageCode ?? "default"}";

            if (useCache && memoryCache.TryGetValue<JobPostingSupplementaryReport?>(cacheKey, out var report) && report != null)
            {
                return report;
            }

            await _cacheLock.WaitAsync(cancellationToken);

            try
            {
                if (useCache && memoryCache.TryGetValue<JobPostingSupplementaryReport?>(cacheKey, out var existingReport) && existingReport != null)
                {
                    return existingReport;
                }

                await importHubClientService.SendInfoAlertAsync($"About to fetch job posting supplementary report from RaaS @ {config.Endpoints.JobPostingSupplementaryReportEndpoint} [Lang: {languageCode ?? "Default"}]...", cancellationToken);

                var response = await restClient.GetXml<JobPostingSupplementaryReport>(
                    config.Endpoints.JobPostingSupplementaryReportEndpoint,
                    languageCode: languageCode,
                    xmlNamespace: config.Endpoints.Raas.JobPostingSupplementaryXmlNamespace,
                    cancellationToken: cancellationToken);

                if (!response.HasData)
                {
                    throw new Exception($"Failed to retrieve job posting supplementary report data from {config.Endpoints.JobPostingSupplementaryReportEndpoint}: {response.Error} {response.ErrorContent}");
                }

                memoryCache.Set(cacheKey, response.Data, TimeSpan.FromMinutes(30));

                return response.Data;
            }
            finally
            {
                _cacheLock.Release();
            }
        }

        public async Task<JobPostingSupplementaryEntry?> GetByJobReqIdAsync(string jobReqId, string? languageCode = null, bool useCache = true, CancellationToken cancellationToken = default)
        {
            var report = await GetReportAsync(languageCode, useCache, cancellationToken);
            return report.Entries.FirstOrDefault(e => e.JobRequisitionGroup?.JobReqId == jobReqId);
        }
    }
}
