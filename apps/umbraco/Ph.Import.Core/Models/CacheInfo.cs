namespace Ph.Import.Core.Models
{
    public sealed class CacheInfo
    {
        /// <summary>
        /// Gets the type of content eg. cached job or cached related jobs
        /// </summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>
        /// Gets the absolute path to where to find the cached file (if it exists)
        /// </summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>
        /// Gets whether the file exists at the <see cref="Path"/> location
        /// </summary>
        public bool FileExists { get; set; }

        public DateTime? CreateTime { get; set; }

        public string? DaysAgo { get; set; }
    }
}
