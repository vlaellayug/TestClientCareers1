using System.Collections;
using System.Reflection;
using System.Text.Json.Serialization;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Processing;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// Processes classes from project assemblies (Ph.*) by serializing all their public properties
    /// into a dictionary format suitable for API responses. This processor automatically handles complex types,
    /// collections, and nested objects by delegating them through the processing pipeline for safe serialization.
    ///
    /// Note: This processor determines eligibility based on assembly membership, not attributes.
    /// Any class from Ph.* assemblies (Ph.Modules, Ph.BasePackage, Ph.Azure.Search, etc.) will be processed.
    /// </summary>
    public class ProjectTypeProcessor : BaseValueProcessor
    {
        /// <summary>
        /// Determines if this processor can handle types from project assemblies (Ph.*).
        /// </summary>
        /// <param name="value">The value to check (used for type inspection)</param>
        /// <param name="valueType">The type to evaluate</param>
        /// <returns>True if the type belongs to a project assembly</returns>
        protected override bool CanHandleSingleValue(object value, Type valueType)
        {
            // Enums must not be reflected as objects (that yields "{}"); let them fall through
            // to DefaultValueProcessor which converts them to their string name.
            return IsProjectType(valueType) && !valueType.IsEnum;
        }

        /// <summary>
        /// Determines if a type belongs to project assemblies that should be processed
        /// for API serialization and Swagger schema generation.
        /// </summary>
        /// <param name="type">The type to evaluate</param>
        /// <returns>True if the type belongs to a supported assembly</returns>
        public static bool IsProjectType(Type type)
        {
            var fullName = type.Assembly.FullName;

            // Include all Ph.* assemblies (Ph.Modules, Ph.BasePackage, etc.)
            return fullName != null &&
                (fullName.StartsWith("Ph."));
        }

        /// <summary>
        /// Asynchronously processes a single object by serializing all public properties into a camelCase dictionary.
        /// Delegates complex property values to other processors for safe serialization.
        /// </summary>
        /// <param name="value">The object to serialize</param>
        /// <param name="context">The processing context for handling nested values</param>
        /// <param name="propertyInfo">Optional property information (not used in this processor)</param>
        /// <returns>A dictionary with camelCase property names and processed values</returns>
        protected override async Task<object?> ProcessSingleValueAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            return await CreatePropertiesAsync(value, context, value.GetType());
        }

        private static async Task<Dictionary<string, object?>> CreatePropertiesAsync(object value, IValueProcessorContext context, Type type)
        {
            var result = new Dictionary<string, object?>();

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!property.CanRead) continue;
                if (property.GetCustomAttribute<JsonIgnoreAttribute>() != null) continue;

                try
                {
                    var propertyValue = property.GetValue(value);
                    if (propertyValue != null)
                    {
                        // Handle dictionaries with string keys specially - convert to object
                        if (propertyValue is IDictionary dictionary &&
                            dictionary.GetType().IsGenericType &&
                            dictionary.GetType().GetGenericArguments()[0] == typeof(string))
                        {
                            var dictResult = new Dictionary<string, object?>();
                            foreach (DictionaryEntry entry in dictionary)
                            {
                                if (entry.Key is string key && entry.Value != null)
                                {
                                    var processedValue = await context.ProcessValueAsync(entry.Value, property);
                                    dictResult[key] = processedValue;
                                }
                            }
                            propertyValue = dictResult;
                        }
                        // Handle collections (but not dictionaries or strings)
                        else if (propertyValue is IEnumerable enumerable && propertyValue is not string)
                        {
                            var items = new List<object?>();
                            foreach (var item in enumerable)
                            {
                                if (item != null)
                                {
                                    var processedItem = await context.ProcessValueAsync(item, property);
                                    items.Add(processedItem);
                                }
                            }
                            propertyValue = items;
                        }
                        else
                        {
                            // Process each property through the pipeline to handle complex types safely
                            propertyValue = await context.ProcessValueAsync(propertyValue, property);
                        }
                    }

                    // Use camelCase for JSON property names
                    result[property.Name.ToCamelCase()] = propertyValue;
                }
                catch
                {
                    // Skip problematic properties
                    result[property.Name.ToCamelCase()] = null;
                }
            }

            return result;
        }
    }
}
