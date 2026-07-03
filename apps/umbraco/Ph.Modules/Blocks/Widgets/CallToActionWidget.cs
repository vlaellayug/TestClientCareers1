using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Widgets
{
    /// <summary>
    /// A CTA banner widget
    /// </summary>
    [PublishedModel("widgetCallToAction")]
    public sealed class CallToActionWidget : WidgetBase
    {
        public CallToActionWidget(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public string? Text => this.Value<string>(PhConstants.Content.Text);

        /// <summary>
        /// Gets the desktop image, if present
        /// </summary>
        [Crop(CropSize.Wide_1216x516, CropDevice.Desktop)]
        [Crop(CropSize.Wide_343x146, CropDevice.Mobile)]
        public MediaWithCrops? Image => this.Value<MediaWithCrops>(PhConstants.Content.Image);

        /// <summary>
        /// Gets the mobile image, if present
        /// </summary>
        public MediaWithCrops? MobileImage => this.Value<MediaWithCrops>(PhConstants.Content.MobileImage);

        public EnhancedLink? Link => this.Value<EnhancedLink>(PhConstants.Content.Link);

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor => this.Value<string>(PhConstants.Content.BackgroundColor);

        /// <summary>
        /// Gets the CTA selected layout
        /// </summary>
        [Required]
        public string Layout => this.Value<string>("layout") ?? string.Empty;
    }
}