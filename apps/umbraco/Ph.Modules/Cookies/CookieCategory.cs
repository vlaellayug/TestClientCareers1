using System.ComponentModel.DataAnnotations;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Cookies
{
    /// <summary>
    /// Represents a cookie category
    /// </summary>
    public sealed class CookieCategory : PublishedContentModel
    {
        public CookieCategory(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Get the friendly title for this cookie category
        /// </summary>
        public string Title => this.Value<string>("title", fallback: Fallback.To(Fallback.DefaultValue, Fallback.Language), defaultValue: this.Name) ?? this.Name ?? "[Category]";

        /// <summary>
        /// Get the rich-text description
        /// </summary>
        public RichTextValue? Description => this.GetRichText("description");

        /// <summary>
        /// Get the classification code (stored in cookies)
        /// </summary>
        [Required]
        public string Code => this.Value<string>("code", fallback: Fallback.ToLanguage) ?? throw new ArgumentNullException(nameof(Code));

        /// <summary>
        /// Gets whether the cookie is necessary and therefore can't be turned off
        /// </summary>
        public bool IsNecessary => this.Value<bool>("necessary");
    }
}
