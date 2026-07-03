namespace Ph.BasePackage.Core
{
    /// <summary>
    /// Optional contract implemented by ATS content models that carry a source-side modified timestamp.
    /// </summary>
    /// <remarks>
    /// The import pipeline reads this to persist the last-seen <see cref="SourceUpdatedAt"/> alongside the indexed job,
    /// so subsequent imports can skip the detail-fetch step for jobs whose source timestamp is unchanged.
    /// Implemented by ATS-side job models (e.g. <c>AshbyJob</c>) in addition to <see cref="INewContent"/>.
    /// </remarks>
    public interface ISourceChangeSignal
    {
        /// <summary>
        /// Gets the source-side last-modified timestamp for this job, if known.
        /// </summary>
        DateTimeOffset? SourceUpdatedAt { get; }
    }
}
