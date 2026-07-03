using Ph.ContentApi.Processing;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Services
{
    /// <summary>
    /// Service for serializing content properties into dictionary structures.
    /// </summary>
    public interface IPropertySerializationService
    {
        /// <summary>
        /// Asynchronously serializes properties from an IPublishedContent instance into a dictionary.
        /// </summary>
        /// <param name="content">The content to serialize properties from.</param>
        /// <param name="context">The value processing context.</param>
        /// <returns>Dictionary of serialized properties keyed by camelCase property names.</returns>
        Task<Dictionary<string, object?>> SerializePropertiesAsync(IPublishedContent content, IValueProcessorContext context);

        /// <summary>
        /// Asynchronously serializes properties from a typed block object into a dictionary.
        /// </summary>
        /// <param name="typedBlock">The typed block object to serialize.</param>
        /// <param name="context">The value processing context.</param>
        /// <returns>Dictionary of serialized properties keyed by camelCase property names.</returns>
        Task<Dictionary<string, object?>> SerializeTypedBlockPropertiesAsync(object typedBlock, IValueProcessorContext context);
    }
}
