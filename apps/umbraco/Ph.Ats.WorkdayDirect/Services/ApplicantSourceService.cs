using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Soap.Models.Apply;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Used to get the applicant source we set on the application
    /// </summary>
    public sealed class ApplicantSourceService : IApplicantSourceService
    {
        private readonly IWorkdayLookupService workdayLookupService;
        private readonly IWorkdayIntegrationsService integrationsService;
        private readonly WorkdaySourceMapping sourceMappingConfig;
        private readonly HashSet<string> _filterSet;
        private readonly Dictionary<string, string> _aliasLookup;

        public ApplicantSourceService(IWorkdayLookupService workdayLookupService, IWorkdayIntegrationsService integrationsService, IOptions<WorkdayConfig> config)
        {
            this.workdayLookupService = workdayLookupService;
            this.integrationsService = integrationsService;

            // Prepare lookups once for efficiency
            sourceMappingConfig = config.Value.Apply.SourceMapping;

            // Create a HashSet for fast Include/Exclude checks.
            _filterSet = new HashSet<string>(sourceMappingConfig.Sources, StringComparer.OrdinalIgnoreCase);

            // Create an inverted dictionary for fast alias lookups (maps alias -> official name).
            _aliasLookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var entry in sourceMappingConfig.Aliases)
            {
                if (!string.IsNullOrEmpty(entry.Value))
                {
                    _aliasLookup[entry.Value] = entry.Key;
                }
            }
        }

        /// <summary>
        /// Takes an incoming source string, applies alias mapping and filtering based on configuration, and returns the corresponding Workday SourceReference (or null if not found or filtered out).
        /// </summary>
        /// <param name="incomingSource">The incoming source string (normally from candidate's session)</param>
        /// <param name="languageCode">The language code to ensure we match against localized Workday source names.</param>
        /// <returns></returns>
        public async Task<SourceReference?> GetApplicantSourceOrDefault(string? incomingSource, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            if (sourceMappingConfig.Mode == MatchingMode.None)
            {
                return null;
            }

            // Get the processed, official source name from our incoming source, using our config logic.
            var officialSourceName = GetOfficialSourceName(incomingSource);

            // Get the default source from config as a fallback.
            // We pass languageCode here to ensure if the default source is cached by language, we get the right one.
            SourceReference? defaultSourceRef = null;

            var defaultSourceValue = await integrationsService.GetApplicantSourceAsync(languageCode, cancellationToken);

            if (defaultSourceValue != null)
            {
                defaultSourceRef = new SourceReference(defaultSourceValue.Reference.Id);
            }

            // If the source was filtered out (e.g., by Include/Exclude) or was empty, return null.
            if (string.IsNullOrEmpty(officialSourceName))
            {
                return defaultSourceRef;
            }

            // Fetch ALL possible sources from the Workday API.
            // Critical: Pass languageCode here so we get the localized descriptors (e.g. "Agency" vs "Agencia")
            // matching the language context of the user.
            var allSources = await workdayLookupService.GetApplicantSourcesAsync(languageCode, cancellationToken);

            // Attempt to find the source in the list from the API.
            // The incoming value can arrive two ways:
            // - As a Workday source key (WID) when the candidate picked it from the "How did you hear about us?"
            //   dropdown, whose option values are the source keys.
            // - As a source label/name (e.g. "LinkedIn") when it comes from a referral-link source string.
            // Match on the key first, then fall back to a case-insensitive label match.
            var workdaySource = allSources.FirstOrDefault(s => s.Key.Equals(officialSourceName, StringComparison.OrdinalIgnoreCase));

            if (workdaySource.Key == null)
            {
                workdaySource = allSources.FirstOrDefault(s => s.Value.Equals(officialSourceName, StringComparison.OrdinalIgnoreCase));
            }

            // If no match was found in the API list, we can't create a reference.
            if (workdaySource.Key == null)
            {
                return defaultSourceRef;
            }

            // A match was found! Construct and return the SourceReference object based on the Key (WID).
            return new SourceReference(workdaySource.Key);
        }

        /// <summary>
        /// Applies the alias mapping and filtering logic from the configuration.
        /// </summary>
        /// <returns>The official source name, or null if filtered out.</returns>
        private string? GetOfficialSourceName(string? incomingSource)
        {
            if (string.IsNullOrEmpty(incomingSource))
            {
                return null;
            }

            // STEP 1: map alias to official name if applicable
            // (Note: The keys in _aliasLookup come from config, so they are likely English or codes, 
            // but this mapping happens before we check against Workday)
            string officialSource = _aliasLookup.GetValueOrDefault(incomingSource, incomingSource);

            // STEP 2: filter based on mode
            return sourceMappingConfig.Mode switch
            {
                MatchingMode.Auto => officialSource,
                MatchingMode.Include => _filterSet.Contains(officialSource) ? officialSource : null,
                MatchingMode.Exclude => !_filterSet.Contains(officialSource) ? officialSource : null,
                _ => officialSource
            };
        }
    }
}