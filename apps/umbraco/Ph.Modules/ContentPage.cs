using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Represents a modular Content Page with content blocks
    /// </summary>
    public sealed class ContentPage : StandardContentWithBlocksModelBase
    {
        public ContentPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }
    }
}