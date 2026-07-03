using System.Reflection;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Processing;
using Umbraco.Cms.Core.Models;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// Processes Umbraco Link objects and converts them to structured LinkItem objects with consistent properties.
    /// </summary>
    public class LinkValueProcessor : BaseValueProcessor
    {
        /// <summary>
        /// Determines if this processor can handle Link types.
        /// </summary>
        /// <param name="value">The value to check (used for type inspection)</param>
        /// <param name="valueType">The type to evaluate for compatibility</param>
        /// <returns>True if the type is a Link</returns>
        protected override bool CanHandleSingleValue(object value, Type valueType)
        {
            return typeof(Link).IsAssignableFrom(valueType);
        }

        /// <summary>
        /// Asynchronously processes a single Umbraco Link object into a structured LinkItem representation.
        /// </summary>
        /// <param name="value">The Link object to process</param>
        /// <param name="context">The processing context (unused in this processor)</param>
        /// <param name="propertyInfo">Optional property information</param>
        /// <returns>A LinkItem object containing link properties</returns>
        protected override Task<object?> ProcessSingleValueAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            if (value is Link link)
            {
                return Task.FromResult<object?>(LinkItemMapper.Map(link));
            }
            return Task.FromResult<object?>(null);
        }
    }
}
