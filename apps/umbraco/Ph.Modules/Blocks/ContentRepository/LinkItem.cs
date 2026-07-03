using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.ContentRepository
{
    /// <summary>
    /// Gets the re-usable link items under the content repository folder
    /// </summary>
    [PublishedModel("itemLink")]
    public sealed class FooterLinkItem : PublishedContentModel
    {
        public FooterLinkItem(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public Link? Link => this.Value<Link>("link");
    }
}
