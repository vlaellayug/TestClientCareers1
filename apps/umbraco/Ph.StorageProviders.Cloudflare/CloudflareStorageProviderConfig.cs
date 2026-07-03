using System.ComponentModel.DataAnnotations;

namespace Ph.StorageProviders.Cloudflare
{
    public class CloudflareStorageProviderConfig
    {
        public const string ConfigSectionName = "StorageProviders:Cloudflare:" + MediaFileSystemName;

        /// <summary>
        /// The media filesystem name.
        /// </summary>
        public const string MediaFileSystemName = "Media";

        /// <summary>
        /// The prefix for the media files name string.
        /// </summary>
        public const string BucketPrefix = "media";

        /// <summary>
        /// The region for the bucket
        /// </summary>
        public string Region { get; set; } = null!;

        /// <summary>
        /// The buckets name string.
        /// </summary>
        [Required]
        public string BucketName { get; set; } = null!;        

        public string? ServiceUrl { get; set; }

        public string? AccessKey { get; set; }
        public string? SecretKey { get; set; }

        /// <summary>
        /// Gets or sets the CDN media root URL.
        /// </summary>
        /// <value>
        /// The CDN media root URL.
        /// </value>
        [Required]
        public required Uri CdnUrl { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to remove the <see cref="Umbraco.Cms.Core.Configuration.Models.GlobalSettings.UmbracoMediaPath"/> from the path, defaults to <c>true</c>.
        /// </summary>
        /// <value>
        ///   <c>true</c> if the media path needs to be removed from the path; otherwise, <c>false</c>.
        /// </value>
        public bool RemoveMediaFromPath { get; set; } = false;
    }
}