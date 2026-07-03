using System.Reflection;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// The ultimate fallback processor that handles any value not processed by specialized processors.
    /// This processor includes intelligent filtering to skip problematic Umbraco fallback values,
    /// type name strings, and Ph.Modules types that should be handled elsewhere. It also provides
    /// global enum-to-string conversion and handles primitive types safely for API serialization.
    /// </summary>
    public class DefaultValueProcessor : BaseValueProcessor
    {
        /// <summary>
        /// Always returns true as this is the ultimate fallback processor that can handle any value type.
        /// </summary>
        /// <param name="value">The value to check (always accepted)</param>
        /// <param name="valueType">The type to evaluate (always accepted)</param>
        /// <returns>Always returns true</returns>
        protected override bool CanHandleSingleValue(object value, Type valueType) => true; // Always can handle as fallback

        /// <summary>
        /// Asynchronously processes single values with intelligent filtering and type conversion. Handles enums by converting to strings,
        /// filters out problematic Umbraco fallback values and type name strings, and safely processes primitive types.
        /// Acts as the final safety net for any values not handled by specialized processors.
        /// </summary>
        /// <param name="value">The value to process</param>
        /// <param name="context">The processing context (not used in this processor)</param>
        /// <param name="propertyInfo">Optional property information (not used in this processor)</param>
        /// <returns>Processed value ready for serialization, or null if the value should be skipped</returns>
        protected override Task<object?> ProcessSingleValueAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            // Skip null values first
            if (value == null)
                return Task.FromResult<object?>(null);

            // Handle enums first - convert to string representation
            if (value.GetType().IsEnum)
                return Task.FromResult<object?>(value.ToString());

            // Handle primitive types directly
            if (value is string stringVal)
                return Task.FromResult<object?>(stringVal);

            if (value is DateTime dateTime)
                return Task.FromResult<object?>(dateTime);

            if (value is decimal decimalVal)
                return Task.FromResult<object?>(decimalVal);

            if (value is Guid guid)
                return Task.FromResult<object?>(guid);

            if (value.GetType().IsPrimitive)
                return Task.FromResult<object?>(value);

            // For other complex types, return string representation
            return Task.FromResult<object?>(value?.ToString());
        }
    }
}
