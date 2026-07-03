using System.Text.Json.Serialization;
using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Minimal job entry for the sitemap endpoint: identifier, all culture-keyed URLs
    /// (for locale alternates), and last-modified date. No display, team, or location data.
    /// </summary>
    public sealed class AllJobsSitemapItem
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// All culture-keyed URLs. Used to emit locale alternates in the sitemap.
        /// </summary>
        [JsonPropertyName("urls")]
        public AzureJobUrl[] Urls { get; set; } = [];

        /// <summary>
        /// When the job was last modified, for the sitemap lastmod entry. Falls back to the
        /// posted/display date when the index has no update date.
        /// </summary>
        [JsonPropertyName("lastModified")]
        public DateTime LastModified { get; set; }

        /// <summary>
        /// Converts an <see cref="AzureJobResult"/> to an <see cref="AllJobsSitemapItem"/>.
        /// </summary>
        /// <param name="job">The Azure job result to convert</param>
        /// <returns>The sitemap item</returns>
        public static AllJobsSitemapItem FromAzureJobResult(AzureJobResult job)
        {
            ArgumentNullException.ThrowIfNull(job);

            return new AllJobsSitemapItem
            {
                Id = job.Id,
                Urls = job.Urls ?? [],
                LastModified = job.UpdateDate ?? job.DisplayDate
            };
        }
    }
}
