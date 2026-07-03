using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Ph.Import.Core.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Optional companion to <see cref="IExternalDataService{N}"/> for ATS providers that expose
    /// a cheap "summary" list endpoint separate from their per-job "detail" endpoint.
    /// </summary>
    /// <remarks>
    /// When the management service detects this interface on the registered external data service,
    /// it can skip the detail fetch for any job whose summary <see cref="JobChangeSignal.SourceUpdatedAt"/>
    /// matches the value persisted from the previous import. Providers that don&apos;t implement this
    /// interface continue using <see cref="IExternalDataService{N}.GetAllNewContentAsync"/> unchanged.
    /// </remarks>
    /// <typeparam name="N">The ATS-side content model.</typeparam>
    public interface IExternalDataWithSignals<N> where N : class, INewContent
    {
        /// <summary>
        /// Fetches the lightweight summary list, projecting each entry to its identifier and source-side modified timestamp.
        /// </summary>
        Task<DataResponse<JobChangeSignal>> GetSummariesAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Fetches the full job details for the given identifiers only.
        /// </summary>
        /// <param name="identifiers">The ATS-side job identifiers to fetch detail for. An empty collection should return an empty response without making any external calls.</param>
        Task<DataResponse<N>> GetDetailsAsync(IReadOnlyCollection<string> identifiers, CancellationToken cancellationToken = default);
    }
}
