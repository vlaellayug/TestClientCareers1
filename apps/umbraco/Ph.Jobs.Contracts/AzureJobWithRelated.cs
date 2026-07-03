namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// Represents an Azure vacancy with a collection of related jobs
    /// </summary>
    /// <remarks>
    /// This is used with the ICachedJobService to cache and return related jobs alongside the main job contents.
    /// But we don't want this field in the index.
    /// </remarks>
    public sealed class AzureJobWithRelated : AzureJob
    {
        /// <summary>
        /// Gets the related jobs
        /// </summary>
        public IEnumerable<AzureJobResult>? RelatedJobs { get; set; }
    }
}
