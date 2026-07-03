using System.Collections;
using System.Reflection;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Processing;
using Ph.ContentApi.Services;
using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// Processes IPublishedContent that has a template (routable pages) and wraps it in ApiContent model
    /// with route information. This processor handles routable pages and runs before ContentItemProcessor.
    /// Non-routable content (widgets, settings, etc.) is handled by ContentItemProcessor.
    /// </summary>
    public class ContentPageProcessor : BaseValueProcessor
    {
        private readonly IPropertySerializationService propertySerializationService;

        public ContentPageProcessor(IPropertySerializationService propertySerializationService)
        {
            this.propertySerializationService = propertySerializationService;
        }

        /// <summary>
        /// Determines if this processor can handle ContentModelBase types (routable pages).
        /// Uses inheritance check instead of template check for better performance and reliability.
        /// </summary>
        /// <param name="value">The value to check</param>
        /// <param name="valueType">The type to evaluate for compatibility</param>
        /// <returns>True if the type inherits from ContentModelBase (routable page)</returns>
        protected override bool CanHandleSingleValue(object value, Type valueType)
        {
            // Check if the type inherits from ContentModelBase (all routable pages inherit from this)
            // This works for both single values and collections since valueType is the element type
            return typeof(ContentModelBase).IsAssignableFrom(valueType);
        }

        /// <summary>
        /// Asynchronously processes a single IPublishedContent with template by wrapping it in ApiContent model
        /// with route information processed through the value processing pipeline.
        /// </summary>
        /// <param name="value">The IPublishedContent to process</param>
        /// <param name="context">The processing context for nested value handling</param>
        /// <param name="propertyInfo">Optional property information</param>
        /// <returns>ApiContent model with properties and route information</returns>
        protected override async Task<object?> ProcessSingleValueAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            if (value is not IPublishedContent content)
                return null;

            return await CreateApiContentAsync(content, context);
        }

        /// <summary>
        /// Asynchronously processes ContentModelBase collections (routable pages) by wrapping each in ApiContent model.
        /// </summary>
        protected override async Task<object?> ProcessCollectionAsync(IEnumerable enumerable, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            var items = new List<ApiContent>();
            foreach (var item in enumerable)
            {
                if (item is ContentModelBase content)
                {
                    var apiContent = await CreateApiContentAsync(content, context);
                    items.Add(apiContent);
                }
            }
            return items.Count > 0 ? items : null;
        }

        /// <summary>
        /// Creates an ApiContent model from IPublishedContent with route information.
        /// Uses shared logic from ContentJsonSerializationService to ensure consistency.
        /// </summary>
        /// <param name="content">The published content to convert</param>
        /// <param name="context">The processing context for value processing</param>
        /// <returns>ApiContent model with properties and route information</returns>
        private async Task<ApiContent> CreateApiContentAsync(IPublishedContent content, IValueProcessorContext context)
        {
            // Use shared helper to create basic ApiContent structure with metadata
            var apiContent = ContentJsonSerializationService.CreateBasicContentModel(content);

            // Add processed properties
            apiContent.Properties = await this.propertySerializationService.SerializePropertiesAsync(content, context);

            return apiContent;
        }
    }
}
