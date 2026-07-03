using System.Reflection;

namespace Ph.ContentApi.Processing
{
    /// <summary>
    /// Represents a processor that can handle specific types of values during serialization.
    /// Processors are ordered by Priority where lower numbers are processed first.
    /// </summary>
    public interface IValueProcessor
    {
        /// <summary>
        /// Determines if this processor can handle the given value type.
        /// </summary>
        /// <param name="value">The value to check for compatibility</param>
        /// <returns>True if this processor can handle the value</returns>
        bool CanHandle(object value);

        /// <summary>
        /// Asynchronously processes the value into a serializable representation.
        /// </summary>
        /// <param name="value">The value to process</param>
        /// <param name="context">The processing context for handling nested values</param>
        /// <param name="propertyInfo">Optional property information for attribute-based processing</param>
        /// <returns>The processed value ready for serialization</returns>
        Task<object?> ProcessAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo = null);
    }

    /// <summary>
    /// Context for processing values through the serialization pipeline.
    /// </summary>
    public interface IValueProcessorContext
    {
        /// <summary>
        /// Asynchronously processes a value through the pipeline.
        /// </summary>
        /// <param name="value">The value to process</param>
        /// <param name="propertyInfo">Optional property information</param>
        /// <returns>The processed value</returns>
        Task<object?> ProcessValueAsync(object? value, PropertyInfo? propertyInfo = null);
    }
}