using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Blocks.Widgets
{
    /// <summary>
    /// Base class for all widgets, providing common properties and methods for widget content.
    /// </summary>
    public abstract class WidgetBase : PublishedContentModel
    {
        protected WidgetBase(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            ContentAlignment = this.Value<string>(PhConstants.Content.ContentAlignment) ?? PhConstants.Content.Centre;
        }

        /// <summary>
        /// Gets the anchor ID for the widget, if present.
        /// </summary>
        public string? AnchorId => this.Value<string>(PhConstants.Content.AnchorID);

        /// <summary>
        /// Gets whether to hide the heading field
        /// </summary>
        public bool HideHeading => this.Value<bool>(PhConstants.Content.HideHeading);

        /// <summary>
        /// Gets whether the block should run in dark mode.
        /// </summary>
        public bool DarkMode => this.Value<bool>(PhConstants.Content.DarkMode);

        /// <summary>
        /// Get the eyebrow text displayed above the heading
        /// </summary>
        public string? EyebrowText => this.Value<string>(PhConstants.Content.EyebrowText);

        /// <summary>
        /// Gets the heading, if present
        /// </summary>
        public IHtmlEncodedString Heading => this.Value<IHtmlEncodedString>(PhConstants.Content.Heading) ?? EmptyHtmlEncodedString.Value;

        /// <summary>
        /// Gets the intro text, if present
        /// </summary>
        public RichTextValue? IntroText => this.GetRichText(PhConstants.Content.IntroText);

        /// <summary>
        /// Get the content alignment layout
        /// </summary>
        public virtual string? ContentAlignment { get; set; }
    }
}
