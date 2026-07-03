namespace Ph.ImageCrops.Configuration
{
    /// <summary>
    /// Configuration for Cloudflare cache purging after crop generation
    /// </summary>
    public class CloudflareCachePurgeConfig
    {
        public const string ConfigSectionName = "ImageCrops:CloudflareCachePurge";

        /// <summary>
        /// Whether Cloudflare cache purging is enabled (default: false)
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Cloudflare Zone ID (found in Cloudflare dashboard under Overview)
        /// </summary>
        public string? ZoneId { get; set; }

        /// <summary>
        /// Cloudflare API Token with Cache Purge permission
        /// </summary>
        public string? ApiToken { get; set; }
    }
}
