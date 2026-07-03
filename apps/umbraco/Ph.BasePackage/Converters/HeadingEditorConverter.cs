using Ph.BasePackage.Core;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.DeliveryApi;
using Umbraco.Cms.Core.Strings;

namespace Ph.BasePackage.Converters
{
    public class HeadingEditorConverter : PropertyValueConverterBase, IDeliveryApiPropertyValueConverter
    {
        public override bool IsConverter(IPublishedPropertyType propertyType) => propertyType.EditorAlias.InvariantEquals("Ph.HeadingEditor");

        public override Type GetPropertyValueType(IPublishedPropertyType propertyType) => typeof(IHtmlEncodedString);

        public override PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType) => PropertyCacheLevel.Element;

        public override object? ConvertIntermediateToObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview)
        {
            if (inter != null)
            {
                var value = inter?.ToString() ?? string.Empty;

                value = value.Replace("<b>", "<strong>");
                value = value.Replace("</b>", "</strong>");

                return new HtmlEncodedString(value);
            }
            else
            {
                return EmptyHtmlEncodedString.Value;
            }
        }

        public PropertyCacheLevel GetDeliveryApiPropertyCacheLevel(IPublishedPropertyType propertyType)
        {
            return PropertyCacheLevel.Elements;
        }

        public Type GetDeliveryApiPropertyValueType(IPublishedPropertyType propertyType)
        {
            return typeof(string);
        }

        public object? ConvertIntermediateToDeliveryApiObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview, bool expanding)
        {
            return ConvertIntermediateToObject(owner, propertyType, referenceCacheLevel, inter, preview)?.ToString();
        }
    }
}
