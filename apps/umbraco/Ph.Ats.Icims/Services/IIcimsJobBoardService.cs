using Ph.Ats.Icims.Models;
using Ph.Rest;

namespace Ph.Ats.Icims.Services
{
    /// <summary>
    /// Public surface of the iCIMS API client used by the import pipeline and
    /// (optionally) the Easy Apply provider adapter.
    /// </summary>
    public interface IIcimsJobBoardService
    {
        /// <summary>
        /// Fetches the lightweight list of currently-published jobs from
        /// <c>GET {Base_URL}/search/portals/{Portal}</c>.
        /// </summary>
        Task<ResponseWrapper<List<IcimsJobSearchResult>>> GetJobSearchResults(CancellationToken cancellationToken = default);

        /// <summary>
        /// Fetches every published job: lists postings first, then fans out to
        /// <c>GET {Base_URL}/jobs/{id}?fields=...</c> for full job detail.
        /// </summary>
        Task<ResponseWrapper<List<IcimsJob>>> GetAllJobs(CancellationToken cancellationToken = default);

        /// <summary>
        /// Fetches full job detail for the supplied iCIMS job ids only. Returns an empty list without
        /// making external calls when <paramref name="ids"/> is empty.
        /// </summary>
        Task<ResponseWrapper<List<IcimsJob>>> GetJobsByIdsAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default);

        /// <summary>Fetches the full requisition for a single iCIMS job id.</summary>
        Task<ResponseWrapper<IcimsJob>> GetJob(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Fetches the full structured address for a <c>(companyId, addressId)</c> pair from
        /// <c>GET /companies/{companyId}/fields/addresses/{addressId}</c>. Results are cached
        /// for the lifetime of the service so a single import run won't repeat lookups for
        /// shared office addresses.
        /// </summary>
        Task<IcimsAddress?> GetAddressAsync(long companyId, long addressId, CancellationToken cancellationToken = default);
    }
}
