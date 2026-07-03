using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Soap;
using Ph.Ats.WorkdayDirect.Soap.Models.Integrations.GetReferencesResponse;
using Ph.SignalR.Hubs;

namespace Ph.Ats.WorkdayDirect.Services
{
    public class IntegrationsService : SoapServiceBase, IWorkdayIntegrationsService
    {
        // Replaced single static fields with Caches keyed by Language Code
        // Key: LanguageCode (or "default")
        // Value: The cached reference
        private static readonly ConcurrentDictionary<string, WorkdayReference?> _recruitingStageCache = new();
        private static readonly ConcurrentDictionary<string, WorkdayReference?> _recruitingSourceCache = new();
        private static readonly ConcurrentDictionary<string, WorkdayReference?> _languageAbilityCache = new();

        public IntegrationsService(ISoapClient soapClient, ILogger<IntegrationChecksService> logger, IOptions<WorkdayConfig> config, IImportHubClientService importHubClientService, IWebHostEnvironment webHostEnvironment)
            : base(soapClient, logger, config, importHubClientService, webHostEnvironment)
        {
        }

        public async Task<List<WorkdayReference>> GetAllReferencesAsync(string referenceIdType, int countPerPage = DefaultPageSize, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return await FetchPagedDataAsync<Get_References_Response, WorkdayReference>(
                (response) => response.Response_Data.Reference_ID.Select(r => r.ToWorkdayReference()).ToList(),
                (response) => response.Response_Data.Reference_ID,
                (response) => response.Response_Results,
                ServiceType.Integrations,
                "Get_References_Request.xml",
                $"references ({referenceIdType})",
                1,
                countPerPage,
                additionalParameters: new Dictionary<string, string>
                {
                    { "Reference_ID_Type", referenceIdType }
                },
                languageCode: languageCode, // << PASSED
                ct: cancellationToken
            );
        }

        public async Task<List<WorkdayReference>> GetReferenceCheckAsync(string referenceIdType, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return await FetchPagedDataAsync<Get_References_Response, WorkdayReference>(
                (response) => response.Response_Data.Reference_ID.Select(r => r.ToWorkdayReference()).ToList(),
                (response) => response.Response_Data.Reference_ID,
                (response) => response.Response_Results,
                ServiceType.Integrations,
                "Get_References_Request.xml",
                $"references ({referenceIdType})",
                pageNumber: 1,
                countPerPage: 1,
                recurse: false,
                maxIterations: 1,
                additionalParameters: new Dictionary<string, string>
                {
                    { "Reference_ID_Type", referenceIdType }
                },
                languageCode: languageCode, // << PASSED
                ct: cancellationToken
            );
        }

        public async Task<WorkdayReference?> GetDefaultRecruitingStageAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            string cacheKey = languageCode ?? "default";

            if (_recruitingStageCache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var reference = await FindWorkdayReferenceAsync(
                    "Recruiting_Stage_ID",
                    config.Apply.InitialRecruitingStage,
                    fallbackToFirst: true,
                    languageCode: languageCode,
                    cancellationToken: cancellationToken);

            _recruitingStageCache.TryAdd(cacheKey, reference);
            return reference;
        }

        public async Task<WorkdayReference?> GetApplicantSourceAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            string cacheKey = languageCode ?? "default";

            if (_recruitingSourceCache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var reference = await FindWorkdayReferenceAsync(
                    "Applicant_Source_ID",
                    config.Apply.SourceMapping.DefaultSource,
                    fallbackToFirst: false,
                    languageCode: languageCode,
                    cancellationToken: cancellationToken);

            _recruitingSourceCache.TryAdd(cacheKey, reference);
            return reference;
        }

        public async Task<WorkdayReference?> GetDefaultLanguageAbilityTypeAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            string cacheKey = languageCode ?? "default";

            if (_languageAbilityCache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var reference = await FindWorkdayReferenceAsync(
                    "Language_Ability_Type_ID",
                    config.Apply.DefaultLanguageAbilityType,
                    fallbackToFirst: true,
                    languageCode: languageCode,
                    cancellationToken: cancellationToken);

            _languageAbilityCache.TryAdd(cacheKey, reference);
            return reference;
        }

        /// <summary>
        /// Finds a Workday reference by fetching a list and searching for a matching term.
        /// </summary>
        private async Task<WorkdayReference?> FindWorkdayReferenceAsync(string referenceId, string? searchTerm, bool fallbackToFirst = false, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            // Pass languageCode to GetAllReferencesAsync to ensure we match against localized descriptors if applicable
            var references = await GetAllReferencesAsync(referenceId, countPerPage: DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);

            if (references == null || references.Count == 0)
            {
                return null;
            }

            // Remove any values excluded for this reference type before matching or falling back. Get_References
            // returns the global reference list, which can include values disabled in the tenant (for example the
            // "Overall" Language Ability Type). Selecting one as the default causes Workday to reject Put_Candidate,
            // so honour the same LookupFilters exclusions applied to candidate-facing lookups. See readme LookupFilters.
            references = ApplyExclusions(referenceId, references);

            if (references.Count == 0)
            {
                return null;
            }

            //  - This helps understand how Reference IDs vs Descriptors are structured.

            // Query to check if the search value exists in any of the reference properties.
            var foundReference = references.FirstOrDefault(s =>
                (s.Reference?.Value?.Equals(searchTerm, StringComparison.OrdinalIgnoreCase) == true) ||
                (s.DataDescriptor?.Equals(searchTerm, StringComparison.OrdinalIgnoreCase) == true) ||
                (s.Reference?.Id?.Equals(searchTerm, StringComparison.OrdinalIgnoreCase) == true)
            );

            if (foundReference == null && fallbackToFirst)
            {
                return references.FirstOrDefault();
            }

            return foundReference;
        }

        /// <summary>
        /// Removes reference values excluded for the given reference type via the configured
        /// <c>LookupFilters</c> exclusions, matching on reference id, value, or descriptor.
        /// </summary>
        /// <param name="referenceType">The Workday reference type, for example <c>Language_Ability_Type_ID</c>.</param>
        /// <param name="references">The fetched references to filter.</param>
        /// <returns>The references with excluded values removed. Returns the input unchanged when no rule applies.</returns>
        private List<WorkdayReference> ApplyExclusions(string referenceType, List<WorkdayReference> references)
        {
            if (!config.LookupFilters.ExclusionsByReferenceType.TryGetValue(referenceType, out var rule))
            {
                return references;
            }

            var excludedIds = new HashSet<string>(
                rule.ExcludedIds.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var excludedLabels = new HashSet<string>(
                rule.ExcludedLabels.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()),
                StringComparer.OrdinalIgnoreCase);

            if (excludedIds.Count == 0 && excludedLabels.Count == 0)
            {
                return references;
            }

            // Match excluded ids against the WID (Reference.Id) and the human-readable reference id
            // (Reference.Value / DataId, e.g. "Overall"), and excluded labels against the descriptor. This lets
            // operators exclude by either the readable Language_Ability_Type_ID or the WID from Get_References.
            return references
                .Where(r =>
                    !excludedIds.Contains(r.Reference.Id) &&
                    !excludedIds.Contains(r.Reference.Value) &&
                    !excludedIds.Contains(r.DataId) &&
                    !excludedLabels.Contains(r.Reference.Value) &&
                    !(r.DataDescriptor != null && excludedLabels.Contains(r.DataDescriptor)))
                .ToList();
        }
    }
}