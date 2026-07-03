using System.Text.Json.Serialization;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// Base class for element types
    /// </summary>
    public abstract class ElementBase : PublishedElementModel
    {
        /// <summary>
        /// Gets the published fallback value
        /// </summary>
        public IPublishedValueFallback FallbackValue { get; private set; }

        public ElementBase(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            Id = content.Key;
            ContentTypeAlias = content.ContentType.Alias;
            FallbackValue = publishedValueFallback;
        }

        /// <summary>
        /// Gets the Id of the content that created this
        /// </summary>
        public Guid Id { get; private set; }

        [JsonPropertyName("contentType")]
        public string ContentTypeAlias { get; set; }
    }
}