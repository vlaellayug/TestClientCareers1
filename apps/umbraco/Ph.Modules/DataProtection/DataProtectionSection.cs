using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentBlocks.Elements;
using Ph.Modules.Blocks.Elements;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.DataProtection
{
    /// <summary>
    /// A repeatable section for the data protection page
    /// </summary>
    [PublishedModel("itemDataProtectionSection")]
    public class DataProtectionSection : ElementBase
    {
        public DataProtectionSection(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            this.FeatureType = content.Value<string>("featureType") ?? string.Empty;
            this.Icon = content.Value<MediaWithCrops>("icon");
            this.Title = content.Value<string>("title") ?? string.Empty;
            this.Banner = content.Value<IHtmlEncodedString>("banner");
            this.Text = content.Value<IHtmlEncodedString>(PhConstants.Content.Text);
            this.CalloutText = content.Value<IHtmlEncodedString>("calloutText");
        }

        /// <summary>
        /// Gets the feature type
        /// </summary>
        public string FeatureType { get; private set; }

        /// <summary>
        /// Gets the icon
        /// </summary>
        [Crop(CropSize.Square_40x40, CropDevice.All)]
        public MediaWithCrops? Icon { get; private set; }

        /// <summary>
        /// Gets the title
        /// </summary>
        [Required]
        public string Title { get; private set; }

        /// <summary>
        /// Gets the banner
        /// </summary>
        public IHtmlEncodedString? Banner { get; private set; }

        /// <summary>
        /// Gets the text
        /// </summary>
        public IHtmlEncodedString? Text { get; private set; }

        /// <summary>
        /// Gets the callout text
        /// </summary>
        public IHtmlEncodedString? CalloutText { get; private set; }
    }
}
