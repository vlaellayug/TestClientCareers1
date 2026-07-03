using System.Collections;
using System.Reflection;

namespace Ph.ContentApi.Processing
{
    /// <summary>
    /// Base class for value processors that provides common functionality for handling both single values
    /// and collections. This eliminates code duplication across processors that need to handle both
    /// enumerable and single value scenarios.
    /// </summary>
    public abstract class BaseValueProcessor : IValueProcessor
    {
        /// <summary>
        /// Determines if this processor can handle a single value of the given type.
        /// This method is called for both single values and to check collection element types.
        /// </summary>
        /// <param name="value">The value to check (may be a single item or used for type checking)</param>
        /// <param name="valueType">The type to evaluate for compatibility</param>
        /// <returns>True if this processor can handle values of the given type</returns>
        protected abstract bool CanHandleSingleValue(object value, Type valueType);

        /// <summary>
        /// Asynchronously processes a single value. This method is called for individual items,
        /// whether they are standalone values or items within a collection.
        /// </summary>
        /// <param name="value">The single value to process</param>
        /// <param name="context">The processing context for handling nested values</param>
        /// <param name="propertyInfo">Optional property information for attribute-based processing</param>
        /// <returns>The processed value ready for serialization</returns>
        protected abstract Task<object?> ProcessSingleValueAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo);

        /// <summary>
        /// Determines if this processor can handle the given value by checking both single values and collections.
        /// For collections, extracts the element type and checks if single items of that type can be handled.
        /// </summary>
        /// <param name="value">The value to check for compatibility</param>
        /// <returns>True if this processor can handle the value</returns>
        public virtual bool CanHandle(object value)
        {
            if (value == null) return false;

            var valueType = value.GetType();

            // Handle collections - check if we can handle the element type
            if (IsEnumerableButNotString(value))
            {
                var elementType = GetElementType(valueType);
                if (elementType != null)
                {
                    // For collection type checking, we pass the collection value but check against element type
                    // This allows processors to make decisions based on both the collection and element type
                    return CanHandleSingleValue(value, elementType);
                }
                return false;
            }

            // Handle single values
            return CanHandleSingleValue(value, valueType);
        }

        /// <summary>
        /// Asynchronously processes the value by delegating to either collection or single value processing.
        /// </summary>
        /// <param name="value">The value to process</param>
        /// <param name="context">The processing context for handling nested values</param>
        /// <param name="propertyInfo">Optional property information for attribute-based processing</param>
        /// <returns>The processed value ready for serialization</returns>
        public virtual async Task<object?> ProcessAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo = null)
        {
            if (value == null) return null;

            // Handle collections
            if (IsEnumerableButNotString(value))
            {
                return await ProcessCollectionAsync((IEnumerable)value, context, propertyInfo);
            }

            // Handle single values
            return await ProcessSingleValueAsync(value, context, propertyInfo);
        }

        /// <summary>
        /// Asynchronously processes a collection by iterating through items and processing each one individually.
        /// Can be overridden by derived classes that need custom collection handling logic.
        /// </summary>
        /// <param name="enumerable">The collection to process</param>
        /// <param name="context">The processing context for handling nested values</param>
        /// <param name="propertyInfo">Optional property information for attribute-based processing</param>
        /// <returns>A list of processed items</returns>
        protected virtual async Task<object?> ProcessCollectionAsync(IEnumerable enumerable, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            var items = new List<object>();
            foreach (var item in enumerable)
            {
                if (item != null)
                {
                    var processedItem = await ProcessSingleValueAsync(item, context, propertyInfo);
                    if (processedItem != null)
                    {
                        items.Add(processedItem);
                    }
                }
            }
            return items;
        }

        /// <summary>
        /// Checks if a value is enumerable but not a string (which is technically enumerable but treated as a primitive).
        /// </summary>
        /// <param name="value">The value to check</param>
        /// <returns>True if the value is enumerable but not a string</returns>
        protected static bool IsEnumerableButNotString(object value) =>
            value is IEnumerable && value is not string;

        /// <summary>
        /// Extracts the element type from a collection type, handling both generic types and arrays.
        /// </summary>
        /// <param name="collectionType">The collection type to analyze</param>
        /// <returns>The element type, or null if it cannot be determined</returns>
        protected static Type? GetElementType(Type collectionType)
        {
            if (collectionType.IsGenericType)
            {
                return collectionType.GetGenericArguments().LastOrDefault();
            }
            if (collectionType.IsArray)
            {
                return collectionType.GetElementType();
            }
            return collectionType;
        }
    }
}