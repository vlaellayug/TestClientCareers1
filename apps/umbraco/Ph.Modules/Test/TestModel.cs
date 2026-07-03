using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Test
{
    /// <summary>
    /// Empty model for testing stuff
    /// </summary>
    [PublishedModel("Test")]
    public class TestModel : PublishedContentModel
    {
        public TestModel(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            this.Settings = content.SiteSettings();
            this.PublishedValueFallback = publishedValueFallback;
        }

        /// <summary>
        /// Gets a reference to the site settings for the first home page
        /// </summary>
        public SiteSettings Settings { get; private set; }

        /// <summary>
        /// Gets the fallback value
        /// </summary>
        public IPublishedValueFallback PublishedValueFallback { get; private set; }
    }
}