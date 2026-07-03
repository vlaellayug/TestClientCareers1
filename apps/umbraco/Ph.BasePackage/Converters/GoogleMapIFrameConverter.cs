using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;

namespace Ph.BasePackage.Converters
{
    /// <summary>
    /// Property Value Converter to return just the URL portion for a google map iFrame
    /// </summary>
    public sealed class GoogleMapIFrameConverter : PropertyValueConverterBase
    {
        public override bool IsConverter(IPublishedPropertyType propertyType)
            => propertyType.EditorAlias.InvariantEquals("Ph.GoogleMapUrl");

        public override Type GetPropertyValueType(IPublishedPropertyType propertyType)
            => typeof(string);

        public override PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType)
            => PropertyCacheLevel.Element;

        public override object? ConvertSourceToIntermediate(IPublishedElement owner, IPublishedPropertyType propertyType, object? source, bool preview)
        {
            return source;
        }

        public override object? ConvertIntermediateToObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview)
        {
            // source should come from ConvertSource and be a string (or null) already

            if (inter != null)
            {
                var node = HtmlAgilityPack.HtmlNode.CreateNode(inter.ToString());

                if (node != null && node.Name == "iframe" && node.Attributes["src"] != null)
                {
                    return node.Attributes["src"].Value;
                }

                return inter.ToString();
            }

            return string.Empty;
        }
    }
}