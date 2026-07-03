using Ph.BasePackage.Core;

namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Represents a model of the content to create, update and delete
    /// </summary>
    /// <remarks>This can be used by the managment service to sync content between ATS and Azure</remarks>
    public sealed class ContentCrudData<T, N>
        where T : class
        where N : class, INewContent
    {
        public ContentCrudData()
        {
            ContentToCreate = [];
            ContentToUpdate = [];
            ContentToDelete = [];
            UnchangedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            JobsToRefreshTimestamp = [];
        }

        /// <summary>
        /// The content to be created
        /// </summary>
        public List<T> ContentToCreate { get; }

        /// <summary>
        /// Gets whether there are is any content to create
        /// </summary>
        public bool HasContentToCreate => ContentToCreate != null && ContentToCreate.Count != 0;

        /// <summary>
        /// The content that requires updating
        /// </summary>
        public List<ContentMap<T, N>> ContentToUpdate { get; }

        /// <summary>
        /// Gets whether there is any content to update
        /// </summary>
        public bool HasContentToUpdate => ContentToUpdate != null && ContentToUpdate.Any(x => x.RequiresUpdating);

        /// <summary>
        /// The content to be deleted
        /// </summary>
        public List<T> ContentToDelete { get; }

        /// <summary>
        /// Gets whether there is any content to delete
        /// </summary>
        public bool HasContentToDelete => ContentToDelete != null && ContentToDelete.Count != 0;

        /// <summary>
        /// Get or set whether to force an update of existing content
        /// </summary>
        public bool ForceUpdate { get; set; }

        /// <summary>
        /// Identifiers of jobs that the summary-skip pipeline determined are unchanged at source and were not
        /// re-fetched. They must remain in the index (i.e. not be added to <see cref="ContentToDelete"/>) and
        /// they must not be rewritten (i.e. not be added to <see cref="ContentToUpdate"/>).
        /// </summary>
        public HashSet<string> UnchangedIds { get; }

        /// <summary>
        /// Jobs whose source-side timestamp has moved on but whose content hash is unchanged. These get a
        /// partial-update write that touches ONLY the stored <c>SourceUpdatedAt</c> field — no other property,
        /// no webhook, no frontend cache invalidation. Without this, a hash-stable / timestamp-moved job would
        /// be re-detail-fetched on every subsequent import indefinitely because the stored signal stays stale.
        /// </summary>
        public List<TimestampRefresh> JobsToRefreshTimestamp { get; }

        /// <summary>
        /// Gets whether there is any timestamp-only refresh work queued.
        /// </summary>
        public bool HasJobsToRefreshTimestamp => JobsToRefreshTimestamp != null && JobsToRefreshTimestamp.Count != 0;
    }

    /// <summary>
    /// A request to refresh the persisted <c>SourceUpdatedAt</c> for a single existing job, leaving every other
    /// field untouched. Issued when an ATS bumps the source timestamp without changing any field that goes into
    /// the content hash (e.g. an internal admin edit that doesn&apos;t affect the displayed posting).
    /// </summary>
    public sealed record TimestampRefresh(string Id, DateTimeOffset? SourceUpdatedAt);
}
