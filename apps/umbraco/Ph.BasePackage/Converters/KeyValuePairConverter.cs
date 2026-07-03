using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;

namespace Ph.BasePackage.Converters
{
    /// <summary>
    /// Property Editor converter for the Ph.KeyValueEditor
    /// </summary>
    public class KeyValuePropertyConverter : IPropertyValueConverter
    {
        public bool IsConverter(IPublishedPropertyType propertyType) => propertyType.EditorAlias.Equals("Ph.KeyValueEditor");

        public Type GetPropertyValueType(IPublishedPropertyType propertyType) => typeof(List<KeyValuePair<string, string>>);

        public PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType) => PropertyCacheLevel.Element;

        public bool? IsValue(object? value, PropertyValueLevel level)
        {
            switch (level)
            {
                case PropertyValueLevel.Source:
                    return value != null && value is List<KeyValuePair<string,string>>;
                default:
                    throw new NotSupportedException($"Invalid level: {level}.");
            }
        }

        public object? ConvertSourceToIntermediate(IPublishedElement owner, IPublishedPropertyType propertyType, object? source, bool preview)
        {
            var interList = new List<KeyValuePair<string, string>>();

            if (source == null)
            {
                return interList;
            }

            var interString = source.ToString();

            if (interString != null && interString.DetectIsJson())
            {
                try
                {
                    var json = JsonConvert.DeserializeObject<JArray>(interString);

                    if (json != null)
                    {
                        foreach (var jt in json)
                        {
                            var kvp = new KeyValuePair<string, string>(jt["key"]?.ToString() ?? string.Empty, jt["value"]?.ToString() ?? string.Empty);
                            interList.Add(kvp);
                        }

                        return interList;
                    }
                }
                catch { /* Hmm, not JSON after all ... */ }
            }

            return interList;
        }

        public object? ConvertIntermediateToObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview)
        {
            if (inter == null)
            {
                return null;
            }

            if (inter is List<KeyValuePair<string, string>>)
            {
                return inter;
            }

            return null;
        }

        public object? ConvertIntermediateToXPath(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview)
        {
            if (inter == null)
            {
                return null;
            }

            return inter.ToString();
        }
    }
}