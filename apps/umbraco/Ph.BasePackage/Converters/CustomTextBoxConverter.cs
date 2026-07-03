using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;

namespace Ph.BasePackage.Converters
{
    /// <summary>
    /// Property Value Converter for custom textboxes that return strings
    /// </summary>
    public sealed class CustomTextBoxConverter : PropertyValueConverterBase
    {
        private static readonly string[] PropertyTypeAliases =
        [
            "Ph.IconTextstring",
            "Ph.TextArea",          
            "Ph.Mp4VideoUrl",
            "Ph.DataSource"
        ];

        public override bool IsConverter(IPublishedPropertyType propertyType)
            => PropertyTypeAliases.InvariantContains(propertyType.EditorAlias);

        public override Type GetPropertyValueType(IPublishedPropertyType propertyType)
            => typeof(string);

        public override PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType)
            => PropertyCacheLevel.Element;

        public override object? ConvertSourceToIntermediate(IPublishedElement owner, IPublishedPropertyType propertyType, object? source, bool preview)
        {
            // in xml a string is: string
            // in the database a string is: string
            // default value is: null
            return source;
        }

        public override object? ConvertIntermediateToObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview)
        {
            // source should come from ConvertSource and be a string (or null) already
            return inter ?? string.Empty;
        }
    }
}