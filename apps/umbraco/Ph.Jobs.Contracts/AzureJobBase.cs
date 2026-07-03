using Azure.Search.Documents.Indexes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using System.Text.Json.Serialization;
using Umbraco.Cms.Core.Hosting;

namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// Base class that contains the key job vacancy fields. <seealso cref="AzureJobResult"/> and <seealso cref="AzureJob"/>
    /// </summary>
    /// <remarks>
    /// This has the very basic fields that all jobs share
    /// </remarks>
    public class AzureJobBase
    {
        /// <summary>
        /// The string used for delimiting lists eg. locations
        /// </summary>
        [JsonIgnore]
        public const string Delimiter = " / ";

        /// <summary>
        /// Gets the unique identifier for the job, which is always lower case
        /// </summary>
        [SimpleField(IsKey = true, IsFilterable = true, IsSortable = true)]
        public string Id { get; set; } = "[Id]";

        /// <summary>
        /// Gets the original ID for the job, which maintains the original case
        /// </summary>
        [SearchableField(IsFilterable = true)]
        public string OriginalId { get; set; } = "[OriginalId]";

        /// <summary>
        /// Gets the job title
        /// </summary>
        [SearchableField(IsSortable = true, SynonymMapNames = [SearchConstants.DefaultSynonymMapName])]
        public string Title { get; set; } = "[Title]";

        /// <summary>
        /// Gets the generated job URLs (for each culture)
        /// </summary>
        /// <remarks>
        /// Azure only can handle arrays, not dictionaries
        /// </remarks>
        public AzureJobUrl[] Urls { get; set; } = [];

        /// <summary>
        /// Gets the URL for the specificed culture. If non found or no culture is passed in then it falls back to default URL.
        /// </summary>
        /// <param name="culture">The culture code</param>
        /// <returns>A relative URL string</returns>
        public string Url(string? culture = null)
        {
            if (this.Urls == null || this.Urls.Length == 0)
            {
                return "#";
            }

            if (string.IsNullOrEmpty(culture))
            {
                return this.Urls.FirstOrDefault(x => x.IsDefault)?.Url ?? "#";
            }

            var url = this.Urls.FirstOrDefault(x => x.Culture?.Equals(culture, StringComparison.OrdinalIgnoreCase) == true)?.Url
                    ?? this.Urls.FirstOrDefault(x => x.Culture?.Contains(culture, StringComparison.OrdinalIgnoreCase) == true)?.Url
                    ?? this.Urls.FirstOrDefault(x => x.IsDefault)?.Url
                    ?? "#";

            return url;
        }

        /// <summary>
        /// Gets the absolute URL for the specificed culture. If non found or no culture is passed in then it falls back to default URL.
        /// </summary>
        /// <param name="request">The current HTTP request (to resolve the base URL)</param>
        /// <param name="culture">The culture code</param>
        /// <returns>The absolute URL, based on the request</returns>
        [Obsolete("Use the Umbraco.Cms.Core.Hosting.IHostingEnvironment version instead")]
        public string UrlAbsolute(HttpRequest request, string? culture = null)
        {
            return new Uri(new Uri(request.GetDisplayUrl()), this.Url(culture)).AbsoluteUri.ToString();
        }

        /// <summary>
        /// Gets the absolute URL for the specificed culture. If non found or no culture is passed in then it falls back to default URL.
        /// </summary>
        /// <param name="hostingEnvironment">The Umbraco hosting environment</param>
        /// <param name="culture">The current culture</param>
        /// <returns>The absolute URL, based on the Umbraco application URL</returns>
        public string UrlAbsolute(IHostingEnvironment hostingEnvironment, string? culture = null)
        {
            return new Uri(hostingEnvironment.ApplicationMainUrl, this.Url(culture)).AbsoluteUri.ToString();
        }

        public override string ToString()
        {
            return $"{Title} [{Id}]";
        }

        /// <summary>
        /// Gets the list of field names to pass to the search service for this instance
        /// </summary>
        public static readonly List<string> FieldNames =
        [
              nameof(Id), nameof(Title), nameof(Urls)
        ];
    }
}
