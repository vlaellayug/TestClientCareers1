using Ph.Ats.WorkdayDirect.Models;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Represents a service for querying Workday Human Resource data
    /// </summary>
    public interface IWorkdayHumanResourcesService
    {
        /// <summary>
        /// Get all job family groups from Workday.
        /// </summary>
        /// <param name="countPerPage">Number per page</param>
        /// <param name="languageCode">Optional language code</param>
        Task<List<WorkdayJobFamilyGroup>> GetAllJobFamilyGroupsAsync(int countPerPage = 500, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all Workday locations.
        /// </summary>
        /// <param name="countPerPage">The number per page</param>
        /// <param name="languageCode">The optional language code</param>
        Task<List<WorkdayLocation>> GetAllLocationsAsync(int countPerPage = 500, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Used for checking connectivity to Workday and to verify that there are locations available.
        /// </summary>
        /// <param name="languageCode">The optional language code</param>
        Task<List<WorkdayLocation>> GetAllLocationsCheckAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Used to check if job family groups are available for a language code
        /// </summary>
        /// <param name="languageCode">The optional language code</param>
        Task<List<WorkdayJobFamilyGroup>> GetJobFamilyGroupsCheckAsync(string? languageCode = null, CancellationToken cancellationToken = default);
    }
}