using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Used to get personal data collection settings based on country code, with support for wildcard defaults.
    /// </summary>
    public sealed class PersonalDataSettingsProvider : IPersonalDataSettingsProvider
    {
        private readonly Dictionary<string, PersonalDataCollectionSettings> countrySettings;
        private readonly PersonalDataCollectionSettings wildcardSettings;

        public PersonalDataSettingsProvider(IOptions<WorkdayConfig> workdayConfig)
        {
            // The configuration is injected here
            this.countrySettings = workdayConfig.Value.Mapping.PersonalDataCollection;

            // Cache the wildcard settings for efficiency.
            // If "*" is not configured, fall back to a default object (all false).
            this.wildcardSettings = countrySettings.GetValueOrDefault("*") ?? new PersonalDataCollectionSettings();
        }

        /// <summary>
        /// Gets the data collection settings for a specific country, falling back to the wildcard ("*") if not found.
        /// </summary>
        /// <param name="countryCode">The two letter country code</param>
        /// <returns>The settings for that country</returns>
        public PersonalDataCollectionSettings GetSettingsForCountry(string countryCode)
        {
            if (string.IsNullOrEmpty(countryCode))
            {
                // If no country is provided, always return the default/wildcard settings.
                return wildcardSettings;
            }

            // Try to find settings for the specific country code (case-insensitive) or return the wildcard settings if not found.
            return countrySettings.GetValueOrDefault(countryCode.ToUpper()) ?? wildcardSettings;
        }
    }
}
