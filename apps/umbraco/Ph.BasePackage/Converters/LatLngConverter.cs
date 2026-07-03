using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;

namespace Ph.BasePackage.Converters
{
    /// <summary>
    /// Property Value Converter to return a lat/lng from the Ph.LatLng editor
    /// </summary>
    public sealed class LatLngConverter : PropertyValueConverterBase
    {
        public override bool IsConverter(IPublishedPropertyType propertyType) => propertyType.EditorAlias.InvariantEquals("Ph.LatLng");

        public override Type GetPropertyValueType(IPublishedPropertyType propertyType) => typeof(ILatLng);

        public override PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType) => PropertyCacheLevel.Element;

        public override object? ConvertSourceToIntermediate(IPublishedElement owner, IPublishedPropertyType propertyType, object? source, bool preview) => source;

        public override object? ConvertIntermediateToObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview)
        {
            if (inter != null && inter.ToString() != null)
            {
                return LatLng.Parse(inter.ToString());
            }

            return null;
        }
    }
}