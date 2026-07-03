using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Service to retrieve and cache lookup values from the integrations service.
    /// </summary>
    public sealed class WorkdayLookupService : IWorkdayLookupService
    {
        private readonly IWorkdayIntegrationsService integrationsService;
        private readonly IMemoryCache memoryCache;
        private readonly WorkdayLookupFilters lookupFilters;

        public WorkdayLookupService(IWorkdayIntegrationsService integrationsService, IMemoryCache memoryCache, IOptions<WorkdayConfig> config)
        {
            this.integrationsService = integrationsService;
            this.memoryCache = memoryCache;
            lookupFilters = config.Value.LookupFilters;
        }

        public Task<List<KeyValuePair<string, string>>> GetCountryAlpha3CodesAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("ISO_3166-1_Alpha-3_Code", item => new KeyValuePair<string, string>(item.DataId ?? item.Reference.Id, item.DataDescriptor ?? item.Reference.Value ?? item.Name), languageCode, cancellationToken);
        }

        public Task<List<KeyValuePair<string, string>>> GetCountryAlpha2CodesAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("ISO_3166-1_Alpha-2_Code", item => new KeyValuePair<string, string>(item.DataId ?? item.Reference.Id, item.DataDescriptor ?? item.Reference.Value ?? item.Name), languageCode, cancellationToken);
        }

        public Task<List<KeyValuePair<string, string>>> GetPhoneTypesAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("Phone_Device_Type_ID", item => new KeyValuePair<string, string>(item.Reference.Id, item.DataDescriptor ?? item.Reference.Value), languageCode, cancellationToken);
        }

        public Task<List<KeyValuePair<string, string>>> GetCountryPhoneCodesAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("Country_Phone_Code_ID", item => new KeyValuePair<string, string>(item.Reference.Id ?? item.Reference.Value, item.DataDescriptor ?? item.Reference.Value), languageCode, cancellationToken);
        }

        /// <summary>
        /// Gets the country phone codes filtered to a single country, identified by its 3-letter ISO country code.
        /// </summary>
        /// <remarks>
        /// Reuses the cached <see cref="GetCountryPhoneCodesAsync"/> list. The country is resolved from the
        /// <c>ISO_3166-1_Alpha-3_Code</c> reference list, then matched against the phone code labels by country name.
        /// Returns an empty list when the country code is unknown or no matching phone code is found.
        /// </remarks>
        /// <param name="countryCode">The 3-letter ISO country code eg. GBR or USA.</param>
        /// <param name="languageCode">The language code for localization.</param>
        public async Task<List<KeyValuePair<string, string>>> GetCountryPhoneCodesForCountryAsync(string countryCode, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            var phoneCodes = await GetCountryPhoneCodesAsync(languageCode, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(countryCode))
            {
                return phoneCodes;
            }

            var countries = await GetCountryAlpha3CodesAsync(languageCode, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            var countryName = countries
                .FirstOrDefault(x => x.Key.Equals(countryCode.Trim(), StringComparison.OrdinalIgnoreCase)).Value;

            if (string.IsNullOrWhiteSpace(countryName))
            {
                return [];
            }

            return phoneCodes
                .Where(x => x.Value.Contains(countryName, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public Task<List<KeyValuePair<string, string>>> GetDegreeTypesAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("Degree_ID", item => new KeyValuePair<string, string>(item.Reference.Id, item.DataDescriptor ?? item.Reference.Value), languageCode, cancellationToken);
        }

        public Task<List<KeyValuePair<string, string>>> GetFieldOfStudyTypesAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("Field_Of_Study_ID", item => new KeyValuePair<string, string>(item.Reference.Id, item.DataDescriptor ?? item.Reference.Value), languageCode, cancellationToken);
        }

        public Task<List<KeyValuePair<string, string>>> GetVeteranStatusesAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("Veteran_Status_ID", item => new KeyValuePair<string, string>(item.Reference.Id, item.DataDescriptor ?? item.Reference.Value), languageCode, cancellationToken);
        }

        public Task<List<KeyValuePair<string, string>>> GetGenderTypesAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("Gender_Code", item => new KeyValuePair<string, string>(item.Reference.Id, item.DataDescriptor ?? item.Reference.Value), languageCode, cancellationToken);
        }

        public Task<List<KeyValuePair<string, string>>> GetLanguagesAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("Language_ID", item => new KeyValuePair<string, string>(item.Reference.Id, item.DataDescriptor ?? item.Reference.Value), languageCode, cancellationToken);
        }

        public Task<List<KeyValuePair<string, string>>> GetLanguageProficiencyAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("Language_Proficiency_ID", item => new KeyValuePair<string, string>(item.Reference.Id, item.DataDescriptor ?? item.Reference.Value), languageCode, cancellationToken);
        }

        public Task<List<KeyValuePair<string, string>>> GetLanguageAbilityTypeAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("Language_Ability_Type_ID", item => new KeyValuePair<string, string>(item.Reference.Id, item.DataDescriptor ?? item.Reference.Value), languageCode, cancellationToken);
        }

        /// <summary>
        /// Gets the sources, such as LinkedIn or Indeed, that applicants can be attributed to.
        /// </summary>
        public Task<List<KeyValuePair<string, string>>> GetApplicantSourcesAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return LookupAndCacheAsync("Applicant_Source_ID", item => new KeyValuePair<string, string>(item.Reference.Id, item.DataDescriptor ?? item.Reference.Value), languageCode, cancellationToken);
        }

        /// <summary>
        /// Gets the configured ethnic types, optionally filtered by a specific 2-letter country code.
        /// </summary>
        /// <param name="countryCode">The 2-letter country code eg. US or GB</param>
        /// <param name="languageCode">The language code for localization</param>
        public async Task<List<KeyValuePair<string, string>>> GetEthnicTypesAsync(string? countryCode = null, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            var results = await LookupAndCacheAsync("Ethnicity_ID", item => new KeyValuePair<string, string>(item.Reference.Id, item.DataDescriptor ?? item.Reference.Value), languageCode, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(countryCode))
            {
                return results.OrderBy(x => x.Value).ToList();
            }

            var countries = await GetCountryAlpha2CodesAsync(languageCode, cancellationToken);

            var country = countries.FirstOrDefault(x => x.Key.Equals(countryCode, StringComparison.OrdinalIgnoreCase)).Value;
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(country))
            {
                return results.OrderBy(x => x.Value).ToList();
            }

            return results.Where(x => x.Value.Contains($"({country})", StringComparison.OrdinalIgnoreCase))
                            .OrderBy(x => x.Value).ToList();
        }

        /// <summary>
        /// Retrieves and caches Workday lookup data for a given reference type.
        /// This method is responsible for fetching data from the integrations service, transforming it using a provided selector, applying filtering and exclusions,
        /// and caching the results for future use.
        /// </summary>
        /// <param name="referenceType">The type of Workday reference to look up (e.g., "CostCenter", "Department").</param>
        /// <param name="selector">A function that transforms a <see cref="WorkdayReference"/> object into a <see cref="KeyValuePair{string, string}"/>.</param>
        /// <param name="languageCode">Optional. The language code to use for the lookup. If null, a default language is used.</param>
        /// <param name="cancellationToken">The cancellation token to observe for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a list of key-value pairs representing the lookup data.</returns>
        private Task<List<KeyValuePair<string, string>>> LookupAndCacheAsync(string referenceType, Func<WorkdayReference, KeyValuePair<string, string>> selector, string? languageCode, CancellationToken cancellationToken)
        {
            // Construct a unique cache key based on the reference type and language code.
            // This ensures that lookups for different reference types or languages are cached separately.
            // If languageCode is null, "default" is used to maintain a consistent cache key format.
            string cacheKey = $"WorkdayLookup:{referenceType}:{languageCode ?? "default"}";

            // Use memoryCache.GetOrCreateAsync to retrieve data from the cache or generate it if it's not present.
            // The lambda expression provided to GetOrCreateAsync will only execute if the cache entry is missing.
            return memoryCache.GetOrCreateAsync(cacheKey, async entry =>
            {
                // Set an absolute expiration for the cache entry to ensure data is refreshed periodically.
                // This prevents stale data from being served indefinitely.
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);

                // Fetch all references of the specified type from the integrations service.
                var response = await integrationsService.GetAllReferencesAsync(referenceType, languageCode: languageCode, cancellationToken: cancellationToken);

                // Process the response if it's not null.
                if (response != null)
                {
                    // Apply the provided selector to transform each WorkdayReference into a KeyValuePair,
                    // retaining the source reference so exclusion/allow rules can match against either the
                    // emitted key (which may be a WID) or the human-readable reference ids/labels.
                    // Filter out entries where the value is null, empty, or contains "(inactive)" (case-insensitive).
                    // This ensures that only valid and active lookup items are included in the cached raw list.
                    var results = response
                        .Select(item => (Pair: selector(item), Source: item))
                        .Where(x => !string.IsNullOrEmpty(x.Pair.Value) && !x.Pair.Value.Contains("(inactive)", StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    // Apply any specific exclusions defined for the reference type.
                    // Then, sort the raw results alphabetically by their value for consistent presentation.
                    return ApplyExclusions(referenceType, results)
                        .OrderBy(x => x.Value)
                        .ToList();
                }

                // If the response is null, return an empty list to indicate no data was found.
                return [];
            })!; // The null-forgiving operator is used because GetOrCreateAsync is guaranteed to return a value when the factory is invoked.
        }

        /// <summary>
        /// Applies exclusion rules to a list of lookup results based on the provided reference type.
        /// This method filters out items where the key (ID) or value (label) matches any of the configured exclusions
        /// for the given reference type, as defined in the "LookupFilters" section of the Workday configuration.
        /// </summary>
        /// <param name="referenceType">The type of lookup reference (e.g., "Worker", "Department") to apply exclusions for.</param>
        /// <param name="results">The initial list of lookup results paired with the source reference they were projected from.</param>
        /// <returns>A new read-only list of lookup results after applying the exclusion rules. If no rules are found for the reference type or no exclusions are defined, the original list is returned.</returns>
        /// <remarks>
        /// Rules are configured in the "LookupFilters" section of the "WorkdayDirect" configuration - see readme.md for more details.
        /// Id matching (<see cref="WorkdayLookupExclusionRule.ExcludedIds"/> and <see cref="WorkdayLookupExclusionRule.AllowedIds"/>)
        /// is checked against the emitted key, the readable reference id (<c>Reference.Value</c>), and the <c>DataId</c>. This lets
        /// config use human-readable ids (e.g. <c>LinkedIn</c>) even when the emitted key is an opaque WID.
        /// </remarks>
        private IReadOnlyList<KeyValuePair<string, string>> ApplyExclusions(
            string referenceType,
            IReadOnlyList<(KeyValuePair<string, string> Pair, WorkdayReference Source)> results)
        {
            // Attempt to retrieve exclusion rules for the specified reference type from the configuration.
            // If no rules are found, return the original results without modification.
            if (!lookupFilters.ExclusionsByReferenceType.TryGetValue(referenceType, out var rule))
            {
                return results.Select(x => x.Pair).ToList();
            }

            // Create a HashSet for efficient lookup of excluded IDs.
            // This set will contain all non-empty, trimmed IDs specified in the exclusion rules, using case-insensitive comparison for matching.
            var excludedIds = new HashSet<string>(
                rule.ExcludedIds.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()),
                StringComparer.OrdinalIgnoreCase);

            // Create a HashSet for efficient lookup of excluded labels.
            // This set will contain all non-empty, trimmed labels specified in the exclusion rules, using case-insensitive comparison for matching.
            var excludedLabels = new HashSet<string>(
                rule.ExcludedLabels.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var allowedIds = new HashSet<string>(
                rule.AllowedIds.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()),
                StringComparer.OrdinalIgnoreCase);

            // If there are no IDs or labels to exclude and no allowlist, return the original results.
            if (excludedIds.Count == 0 && excludedLabels.Count == 0 && allowedIds.Count == 0)
            {
                return results.Select(x => x.Pair).ToList();
            }

            // Filter the results:
            // - Exclude any item whose id (emitted key, readable reference value, or DataId) is present in the 'excludedIds' set.
            // - Exclude any item whose value (label) is present in the 'excludedLabels' set.
            // - When an allowlist is configured, further restrict to only items whose id appears in it.
            return results
                .Where(x => !MatchesId(x, excludedIds) && !excludedLabels.Contains(x.Pair.Value))
                .Where(x => allowedIds.Count == 0 || MatchesId(x, allowedIds))
                .Select(x => x.Pair)
                .ToList();
        }

        /// <summary>
        /// Determines whether the configured id set matches a lookup result by any of the ids it can be
        /// identified by: the emitted key, the readable reference id (<c>Reference.Value</c>), or the <c>DataId</c>.
        /// </summary>
        private static bool MatchesId((KeyValuePair<string, string> Pair, WorkdayReference Source) item, HashSet<string> ids)
        {
            return ids.Contains(item.Pair.Key)
                || (!string.IsNullOrEmpty(item.Source.Reference.Value) && ids.Contains(item.Source.Reference.Value))
                || (!string.IsNullOrEmpty(item.Source.DataId) && ids.Contains(item.Source.DataId));
        }
    }
}
