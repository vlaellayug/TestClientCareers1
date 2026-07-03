using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Represents the generic grid listing page that displays all child items in a paginated grid
    /// </summary>
    public sealed class ListingPage : StandardContentModelBase, IHasBodyText
    {
        public ListingPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the main body rich-text content (intro text)
        /// </summary>
        public RichTextValue? BodyText => this.GetRichText("bodyText");

        /// <summary>
        /// Gets how many child items to show per page in the listing
        /// </summary>
        public int PageSize => this.Value<int>("pageSize", fallback: Fallback.ToDefaultValue, defaultValue: 12);
    }
}
