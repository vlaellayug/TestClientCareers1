using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Represents a generic article page
    /// </summary>
    public sealed class Article : StandardContentModelBase, IHasBodyText
    {
        public Article(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the main body rich-text content
        /// </summary>
        public RichTextValue? BodyText => this.GetRichText("bodyText");
    }
}