using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.BasePackage.ViewModels
{
    /// <summary>
    /// Base model for published element blocks you can inherit from
    /// </summary>
    public class ElementBlockBase : PublishedElementModel
    {
        /// <summary>
        /// Instantiate from published content
        /// </summary>
        public ElementBlockBase(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            this.Heading = content.Value<string>("heading") ?? string.Empty;
            this.Text = content.Value<string>("text");
            this.Link = content.Value<Link>("link");
            this.Image = content.Value<IPublishedContent>("image");
        }

        /// <summary>
        /// Gets the heading text
        /// </summary>
        public string Heading { get; private set; } = string.Empty;

        /// <summary>
        /// Gets the image
        /// </summary>
        public IPublishedContent? Image { get; private set; }

        /// <summary>
        /// Gets whether an image has been set
        /// </summary>
        public bool HasImage => this.Image != null;

        /// <summary>
        /// Gets the text
        /// </summary>
        public string? Text { get; private set; }

        /// <summary>
        /// Gets the link
        /// </summary>
        public Link? Link { get; private set; }

        /// <summary>
        /// Gets whether a link has been set
        /// </summary>
        public bool HasLink => this.Link != null;
    }
}
