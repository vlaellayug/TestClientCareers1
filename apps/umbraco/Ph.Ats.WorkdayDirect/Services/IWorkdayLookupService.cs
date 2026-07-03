namespace Ph.Ats.WorkdayDirect.Services
{
    // <summary>
    /// Defines the contract for a service that provides cached lookup data.
    /// </summary>
    /// <remarks>
    /// Much of this comes from the Integrations servic references
    /// <remarks
    public interface IWorkdayLookupService
    {
        Task<List<KeyValuePair<string, string>>> GetCountryAlpha3CodesAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetCountryAlpha2CodesAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetPhoneTypesAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetCountryPhoneCodesAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetCountryPhoneCodesForCountryAsync(string countryCode, string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetDegreeTypesAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetFieldOfStudyTypesAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetVeteranStatusesAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetGenderTypesAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetLanguagesAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetLanguageProficiencyAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetLanguageAbilityTypeAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetApplicantSourcesAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<List<KeyValuePair<string, string>>> GetEthnicTypesAsync(string? country = null, string? languageCode = null, CancellationToken cancellationToken = default);
    }
}