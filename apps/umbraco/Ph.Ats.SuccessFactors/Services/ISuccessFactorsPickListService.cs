using Ph.Ats.SuccessFactors.Models;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Provides picklist and country lookups required by the generic SuccessFactors application adapter.
    /// </summary>
    public interface ISuccessFactorsPickListService
    {
        /// <summary>
        /// Gets countries using localized labels and ISO-2 codes.
        /// </summary>
        Task<ResponseWrapper<SapODataResponse<Country>>> GetCountriesAsync(string locale = DefaultValues.Locale, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a localized lookup dictionary for a picklist.
        /// </summary>
        Task<Dictionary<string, string>> GetAllListOptionsLookupForLocaleAsync(string listId, string? locale = null, PicklistValueType keyType = PicklistValueType.Id, PickListOrderByType orderBy = PickListOrderByType.Default, string status = "ACTIVE", CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets localized picklist labels for a list and optional parent option.
        /// </summary>
        Task<List<PicklistLabel>> GetPicklistLabelsAsync(string listId, string locale, string status = "ACTIVE", string? parentExternalCode = null, string? parentId = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a picklist option by its numeric id.
        /// </summary>
        Task<PicklistOption?> GetPicklistOptionByIdAsync(string optionId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Resolves a country label to its SuccessFactors external code.
        /// </summary>
        Task<string?> ResolveCountryExternalCodeByLabelAsync(string countryLabel, string locale, CancellationToken cancellationToken = default);
    }
}
