using Ph.Ats.WorkdayDirect.Config;

namespace Ph.Ats.WorkdayDirect.Services
{
    public interface IPersonalDataSettingsProvider
    {
        /// <summary>
        /// Gets the data collection settings for a specific country, falling back to the wildcard ("*") if not found.
        /// </summary>
        /// <param name="countryCode">The 2-letter ISO country code.</param>
        /// <returns>The applicable personal data collection settings.</returns>
        PersonalDataCollectionSettings GetSettingsForCountry(string countryCode);
    }
}
