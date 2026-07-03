using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json.Serialization;
using Ph.ContentApi.Configuration;

namespace Ph.ContentApi.Caching
{
    public static class PropertyInfoCache
    {
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> contentPropertiesCache = new();
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> elementPropertiesCache = new();
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> summaryPropertiesCache = new();

        public static PropertyInfo[] GetContentProperties(Type contentType)
        {
            return contentPropertiesCache.GetOrAdd(contentType, type =>
                GetFilteredProperties(type, SerializationOptions.ExcludedContentProperties));
        }

        public static PropertyInfo[] GetElementProperties(Type elementType)
        {
            return elementPropertiesCache.GetOrAdd(elementType, type =>
                GetFilteredProperties(type, SerializationOptions.ExcludedElementProperties));
        }

        private static PropertyInfo[] GetFilteredProperties(Type type, HashSet<string> excludedProperties)
        {
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var result = new List<PropertyInfo>();

            foreach (var property in properties)
            {
                if (IsValidProperty(property, excludedProperties))
                {
                    result.Add(property);
                }
            }

            return result.ToArray();
        }

        private static bool IsValidProperty(PropertyInfo property, HashSet<string> excludedProperties)
        {
            if (!property.CanRead)
                return false;

            if (property.GetMethod?.IsPublic != true)
                return false;

            if (property.GetMethod.IsStatic)
                return false;

            if (excludedProperties.Contains(property.Name))
                return false;

            if (property.GetCustomAttribute<JsonIgnoreAttribute>() != null)
                return false;

            return true;
        }

        public static void ClearCache()
        {
            contentPropertiesCache.Clear();
            elementPropertiesCache.Clear();
            summaryPropertiesCache.Clear();
        }
    }
}