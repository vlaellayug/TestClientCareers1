using Ph.Ats.Ashby.Models;
using Ph.Rest;
using System.Text.Json;

namespace Ph.Ats.Ashby.Services
{
    /// <summary>
    /// Service contract for the Ashby ATS API.
    /// </summary>
    public interface IAshbyJobBoardService
    {
        Task<ResponseWrapper<List<AshbyJobPosting>>> GetJobPostingsList(bool listed = true, CancellationToken cancellationToken = default);

        Task<ResponseWrapper<List<AshbyJob>>> GetAllJobs(bool listed = true, CancellationToken cancellationToken = default);

        /// <summary>
        /// Fans out <c>jobPosting.info</c> calls for the given identifiers only (throttled by
        /// <c>AshbyConfig.MaxConcurrentRequests</c>) and resolves locations against a single
        /// <c>location.list</c> response. Returns an empty list without making any external
        /// calls when <paramref name="ids"/> is empty.
        /// </summary>
        Task<ResponseWrapper<List<AshbyJob>>> GetJobsByIdsAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default);

        Task<ResponseWrapper<AshbyJob>> GetJob(string id, CancellationToken cancellationToken = default);

        Task<ResponseWrapper<JsonElement>> GetApiKeyInfo(CancellationToken cancellationToken = default);

        Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all locations from <c>location.list</c>, transparently following pagination.
        /// </summary>
        /// <param name="includeArchived">When true, archived locations are returned.</param>
        /// <param name="includeLocationHierarchy">When true, regions are returned alongside locations.</param>
        /// <param name="syncToken">Optional sync token from a previous full sync to perform an incremental sync.</param>
        Task<ResponseWrapper<List<AshbyLocation>>> GetAllLocations(
            bool includeArchived = false,
            bool includeLocationHierarchy = false,
            string? syncToken = null,
            CancellationToken cancellationToken = default);
    }
}
