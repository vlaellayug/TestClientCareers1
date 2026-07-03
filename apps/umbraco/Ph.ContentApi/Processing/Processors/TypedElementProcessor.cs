using System.Reflection;
using Ph.ContentApi.Services;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// Processes both individual typed elements and collections of elements that inherit from PublishedElementModel.
    /// This unified processor handles the serialization of custom block elements and element collections,
    /// ensuring they are properly processed through the element serialization service while maintaining
    /// type safety and proper collection handling for API responses.
    /// </summary>
    public class TypedElementProcessor : BaseValueProcessor
    {
        private readonly IPropertySerializationService propertySerializationService;

        /// <summary>
        /// Initializes a new instance with the required element serialization service.
        /// </summary>
        /// <param name="propertySerializationService">Service for serializing typed elements</param>
        public TypedElementProcessor(IPropertySerializationService propertySerializationService)
        {
            this.propertySerializationService = propertySerializationService;
        }

        /// <summary>
        /// Determines if this processor can handle PublishedElementModel elements.
        /// </summary>
        /// <param name="value">The value to check (used for type inspection)</param>
        /// <param name="valueType">The type to evaluate for compatibility</param>
        /// <returns>True if the type inherits from PublishedElementModel</returns>
        protected override bool CanHandleSingleValue(object value, Type valueType)
        {
            return typeof(PublishedElementModel).IsAssignableFrom(valueType);
        }

        /// <summary>
        /// Asynchronously processes a single PublishedElementModel element by delegating to the element serialization service.
        /// </summary>
        /// <param name="value">The element to process</param>
        /// <param name="context">The processing context for nested value handling</param>
        /// <param name="propertyInfo">Optional property information (not used in this processor)</param>
        /// <returns>Serialized element or null if processing fails</returns>
        protected override async Task<object?> ProcessSingleValueAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            return await this.propertySerializationService.SerializeTypedBlockPropertiesAsync(value, context);
        }
    }
}
