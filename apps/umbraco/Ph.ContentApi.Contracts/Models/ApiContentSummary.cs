using Ph.ContentApi.Contracts.Extensions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Contracts.Models
{
    /// <summary>
    /// Content summary for API responses. Includes basic metadata (id, name, type, route, dates)
    /// </summary>
    public class ApiContentSummary
    {
        private readonly IPublishedContent content;

        public ApiContentSummary(IPublishedContent content)
        {
            this.content = content;
        }

        /// <summary>
        /// Content unique identifier.
        /// </summary>
        public Guid Id => this.content.Key;

        /// <summary>
        /// Content name/title.
        /// </summary>
        public string Name => this.content.Name;

        /// <summary>
        /// Content type alias.
        /// </summary>
        public string ContentType => this.content.ContentType.Alias;

        /// <summary>
        /// Content creation date.
        /// </summary>
        public DateTime CreateDate => this.content.CreateDate;

        /// <summary>
        /// Content last update date.
        /// </summary>
        public DateTime UpdateDate => this.content.UpdateDate;

        /// <summary>
        /// Content route information.
        /// </summary>
        public RouteInfo? Route => RouteInfoHelper.CreateRouteInfo(this.content);
    }
}