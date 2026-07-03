using Ph.BasePackage.Models;
using Ph.Jobs.Contracts;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// Capability marker implemented by <see cref="AzureDataRepositoryService"/> that exposes the partial-update
    /// path for refreshing only <see cref="AzureJob.SourceUpdatedAt"/>. Kept as a separate interface so the
    /// summary-skip pipeline can pattern-match for it without adding partial-update concerns to the generic
    /// <see cref="Ph.Import.Core.Services.IDataRespositoryService{T}"/> abstraction.
    /// </summary>
    public interface IAzureTimestampRefresher
    {
        /// <summary>
        /// Applies a batch of partial-update patches that touch ONLY the persisted <c>SourceUpdatedAt</c> field
        /// on each existing document. No other field is written and no webhook is published.
        /// </summary>
        Task<AlertModel> RefreshSourceTimestamps(List<AzureJobTimestampPatch> patches, CancellationToken cancellationToken = default);
    }
}
