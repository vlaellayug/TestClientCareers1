using System.Collections;
using System.Reflection;
using Ph.ContentApi.Processing;
using Ph.ContentApi.Services;
using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// Processes non-routable IPublishedContent objects (content items without templates) by serializing their public properties.
    /// Handles content repository items like widgets, settings, and other non-routable content.
    /// Routable pages (content with templates) are handled by ContentPageProcessor.
    /// Uses IPropertySerializationService to serialize properties through the value processing pipeline.
    /// </summary>
    public class ContentItemProcessor : BaseValueProcessor
    {
        private readonly IPropertySerializationService propertySerializationService;

        public ContentItemProcessor(IPropertySerializationService propertySerializationService)
        {
            this.propertySerializationService = propertySerializationService;
        }

        /// <summary>
        /// Determines if this processor can handle IPublishedContent types that do NOT inherit from ContentModelBase.
        /// Only handles non-routable content items (widgets, settings, content repository items, etc.).
        /// Routable pages (ContentModelBase subclasses) are handled by ContentPageProcessor.
        /// </summary>
        /// <param name="value">The value to check (used for type inspection)</param>
        /// <param name="valueType">The type to evaluate for compatibility</param>
        /// <returns>True if the type is IPublishedContent but NOT ContentModelBase (non-routable content item)</returns>
        protected override bool CanHandleSingleValue(object value, Type valueType)
        {
            // Check if it's IPublishedContent but NOT ContentModelBase
            // ContentModelBase types are routable pages, everything else is content repository items
            return typeof(IPublishedContent).IsAssignableFrom(valueType)
                   && !typeof(ContentModelBase).IsAssignableFrom(valueType);
        }

        /// <summary>
        /// Asynchronously processes a single typed IPublishedContent object by delegating to the property serialization service.
        /// </summary>
        /// <param name="value">The IPublishedContent to process</param>
        /// <param name="context">The processing context for nested value handling</param>
        /// <param name="propertyInfo">Optional property information</param>
        /// <returns>Dictionary of serialized properties or null if processing fails</returns>
        protected override async Task<object?> ProcessSingleValueAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            if (value is IPublishedContent content)
            {
                return await this.propertySerializationService.SerializePropertiesAsync(content, context);
            }
            return null;
        }

        /// <summary>
        /// Asynchronously processes IPublishedContent collections by serializing each item's properties.
        /// </summary>
        protected override async Task<object?> ProcessCollectionAsync(IEnumerable enumerable, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            var items = new List<object>();
            foreach (var item in enumerable)
            {
                if (item is IPublishedContent publishedItem)
                {
                    var processedItem = await this.propertySerializationService.SerializePropertiesAsync(publishedItem, context);
                    if (processedItem != null)
                    {
                        items.Add(processedItem);
                    }
                }
            }
            return items.Count > 0 ? items : null;
        }
    }
}
