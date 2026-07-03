using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;

namespace Ph.BasePackage.Converters.EnhancedLinkPicker
{
    /// <summary>
    /// Value editor that enriches stored Enhanced Link Picker JSON with the resolved
    /// node name and url for each internal (UDI) link, so the back office can display
    /// links that only carry a UDI (e.g. content migrated from Umbraco.MultiUrlPicker).
    /// Resolution happens server-side in <see cref="ToEditor"/>, mirroring Umbraco's
    /// MultiUrlPickerValueEditor; the Angular view simply displays what it is given.
    /// </summary>
    public class EnhancedLinkPickerValueEditor : DataValueEditor
    {
        private readonly IEntityService _entityService;
        private readonly IPublishedUrlProvider _publishedUrlProvider;

        /// <summary>Initializes a new instance of the <see cref="EnhancedLinkPickerValueEditor"/> class.</summary>
        public EnhancedLinkPickerValueEditor(
            ILocalizedTextService localizedTextService,
            IShortStringHelper shortStringHelper,
            IJsonSerializer jsonSerializer,
            IIOHelper ioHelper,
            DataEditorAttribute attribute,
            IEntityService entityService,
            IPublishedUrlProvider publishedUrlProvider)
            : base(localizedTextService, shortStringHelper, jsonSerializer, ioHelper, attribute)
        {
            _entityService = entityService;
            _publishedUrlProvider = publishedUrlProvider;
        }

        /// <inheritdoc />
        public override object? ToEditor(IProperty property, string? culture = null, string? segment = null)
        {
            var value = property.GetValue(culture, segment)?.ToString();
            if (string.IsNullOrWhiteSpace(value))
            {
                return base.ToEditor(property, culture, segment);
            }

            JArray array;
            try
            {
                array = JArray.Parse(value);
            }
            catch (JsonException)
            {
                return base.ToEditor(property, culture, segment);
            }

            foreach (JObject item in array.OfType<JObject>())
            {
                var udiString = item["udi"]?.ToString();
                if (string.IsNullOrWhiteSpace(udiString)
                    || !UdiParser.TryParse(udiString, out Udi? udi)
                    || udi is not GuidUdi guidUdi)
                {
                    continue;
                }

                var isMedia = guidUdi.EntityType == Constants.UdiEntityType.Media;
                var entity = _entityService.Get(guidUdi.Guid, isMedia ? UmbracoObjectTypes.Media : UmbracoObjectTypes.Document);
                if (entity is null)
                {
                    continue;
                }

                item["nodeName"] = entity.Name;

                // Mirror Umbraco's MultiUrlPicker: surface the resolved route, which is "#" when the
                // target is unpublished/unroutable. That "#" is the visible "unpublished" indicator.
                item["url"] = isMedia
                    ? _publishedUrlProvider.GetMediaUrl(guidUdi.Guid, culture: culture)
                    : _publishedUrlProvider.GetUrl(guidUdi.Guid, culture: culture);
            }

            return array;
        }
    }
}
