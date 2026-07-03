namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Represents the response from a cache info request
    /// </summary>
    public sealed class CacheInfoResponse
    {
        /// <summary>
        /// Get info on each cached item
        /// </summary>
        public List<CacheInfo> CachedItems { get; } = [];

        /// <summary>
        /// Gets whether any of the items are cached
        /// </summary>
        public bool HasCachedItems => this.CachedItems.Any(x => x.FileExists);
    }
}
