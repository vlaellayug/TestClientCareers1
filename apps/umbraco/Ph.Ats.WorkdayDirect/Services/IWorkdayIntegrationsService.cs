using Ph.Ats.WorkdayDirect.Models;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Service for querying the Workday Integrations endpoint
    /// </summary>
    public interface IWorkdayIntegrationsService
    {
        /// <summary>
        /// Gets all references that match a given reference type eg. Job_Family_ID or Country_Region_ID
        /// </summary>
        /// <param name="referenceIdType">The reference ID</param>
        /// <param name="countPerPage">Maxiumum items to request at once</param>
        /// <returns>All the matching references</returns>
        Task<List<WorkdayReference>> GetAllReferencesAsync(string referenceIdType, int countPerPage = 500, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Used to check connectivity to Workday and to verify that there are references available of a specific type.
        /// </summary>
        /// <param name="referenceIdType">The reference ID</param>
        Task<List<WorkdayReference>> GetReferenceCheckAsync(string referenceIdType, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the default recruiting stage based on config.
        /// Attempts to retrieve the configured initial recruiting stage but falls back to the first available stage if not found.
        /// </summary>
        /// <returns>A Workday reference</returns>
        Task<WorkdayReference?> GetDefaultRecruitingStageAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Attempts to retrieve the configured applicant source from Workday based on the config.
        /// </summary>
        /// <returns>A Workday reference</returns>
        Task<WorkdayReference?> GetApplicantSourceAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the default language ability type based on config.
        /// Attempts to retrieve the configured type but falls back to the first available type if not found.
        /// </summary>
        /// <returns>A Workday reference</returns>
        Task<WorkdayReference?> GetDefaultLanguageAbilityTypeAsync(string? languageCode = null, CancellationToken cancellationToken = default);
    }
}