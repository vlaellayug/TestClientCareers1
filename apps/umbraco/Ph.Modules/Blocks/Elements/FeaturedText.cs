using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// A simple element with a heading and supporting text
    /// </summary>
    [PublishedModel("itemFeaturedText")]
    public sealed class FeaturedText : ElementBase
    {
        public FeaturedText(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            Heading = content.Value<string>(PhConstants.Content.Heading) ?? string.Empty;
            Text = content.Value<string>(PhConstants.Content.Text);
        }

        /// <summary>
        /// Gets the heading
        /// </summary>
        [Required]
        public string Heading { get; private set; }

        /// <summary>
        /// Gets the supporting text
        /// </summary>
        public string? Text { get; private set; }
    }
}
