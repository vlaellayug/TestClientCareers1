using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Rest;
using Ph.Ats.WorkdayDirect.Rest.Models.Report;
using Ph.SignalR.Hubs;

namespace Ph.Ats.WorkdayDirect.Services
{
    public sealed class QuestionnaireService : IQuestionnaireService
    {
        private readonly IWorkdayRestClient restClient;
        private readonly WorkdayConfig config;
        private readonly IImportHubClientService importHubClientService;
        private readonly IMemoryCache memoryCache;
        private readonly SemaphoreSlim _cacheLock = new(1, 1);

        // Base cache key prefix
        private const string CacheKeyPrefix = "Happydance:Workday.QuestionnairesReport";

        public QuestionnaireService(IWorkdayRestClient restClient, IOptions<WorkdayConfig> config, IImportHubClientService importHubClientService, IMemoryCache memoryCache)
        {
            this.restClient = restClient;
            this.config = config.Value;
            this.importHubClientService = importHubClientService;
            this.memoryCache = memoryCache;
        }

        public async Task<QuestionnairesReport> GetQuestionnairesReportAsync(string? languageCode = null, bool useCache = true, CancellationToken cancellationToken = default)
        {
            // Create a unique cache key for this language context
            string cacheKey = $"{CacheKeyPrefix}:{languageCode ?? "default"}";

            // Check if the report is already cached.
            if (useCache && memoryCache.TryGetValue<QuestionnairesReport?>(cacheKey, out var report) && report != null)
            {
                return report;
            }

            // If not cached, acquire a lock to prevent multiple concurrent fetches.
            // Note: This lock serializes all fetches regardless of language to protect the server, 
            // but you could use a ConcurrentDictionary of locks if you wanted to fetch EN and ES in parallel.
            await _cacheLock.WaitAsync(cancellationToken);

            try
            {
                // Double-check cache after acquiring lock (standard pattern)
                if (useCache && memoryCache.TryGetValue<QuestionnairesReport?>(cacheKey, out var existingReport) && existingReport != null)
                {
                    return existingReport;
                }

                await importHubClientService.SendInfoAlertAsync($"About to fetch questionnaires report from Workday [Lang: {languageCode ?? "Default"}]...", cancellationToken);

                // Pass languageCode to RestClient so it uses the correct Auth Token
                var response = await restClient.GetXml<QuestionnairesReport>(
                    config.Endpoints.QuestionnaireReportEndpoint,
                    languageCode: languageCode,
                    xmlNamespace: config.Endpoints.Raas.XmlNamespace,
                    cancellationToken: cancellationToken);

                if (!response.HasData)
                {
                    throw new Exception($"Failed to retrieve questionnaires report: {response.Error} {response.ErrorContent}");
                }

                // Cache the report before returning
                memoryCache.Set(cacheKey, response.Data, TimeSpan.FromMinutes(30));

                return response.Data;
            }
            finally
            {
                _cacheLock.Release();
            }
        }

        public async Task<QuestionnaireEntry?> GetQuestionnaireByIdAsync(string id, string? languageCode = null, bool useCache = true, CancellationToken cancellationToken = default)
        {
            var report = await GetQuestionnairesReportAsync(languageCode, useCache, cancellationToken);

            var questionnaire = report.Questionnaires.FirstOrDefault(q => q.QuestionnaireID == id);

            return questionnaire;
        }

        public async Task<Questionnaire?> GetQuestionnaireFullByIdAsync(string id, string? languageCode = null, bool useCache = true, CancellationToken cancellationToken = default)
        {
            var entry = await GetQuestionnaireByIdAsync(id, languageCode, useCache, cancellationToken);

            if (entry == null)
            {
                await importHubClientService.SendWarningAlertAsync($"Questionnaire with ID {id} not found.", cancellationToken);
                return null;
            }

            return entry.ToQuestionnaire();
        }
    }
}
