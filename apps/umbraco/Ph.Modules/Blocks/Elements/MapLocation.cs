using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// An individual map location pin shown on a <see cref="LocationsMapBlock"/>.
    /// </summary>
    [PublishedModel("itemMapLocation")]
    public sealed class MapLocation : ElementBase
    {
        public MapLocation(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            Name = content.Value<string>("name");
            LatLng = content.Value<ILatLng>("latLng");
            Description = content.Value<IHtmlEncodedString>("description") ?? EmptyHtmlEncodedString.Value;
            Image = content.Value<MediaWithCrops>("image");
            JobSearchUrl = content.Value<string>("jobSearchUrl");
            LocationType = content.Value<string>("locationType");
        }

        /// <summary>
        /// Display name for the pin and the modal title.
        /// </summary>
        public string? Name { get; private set; }

        /// <summary>
        /// Coordinates of the pin.
        /// </summary>
        [Required]
        public ILatLng? LatLng { get; private set; }

        /// <summary>
        /// Rich text shown in the pin modal.
        /// </summary>
        public IHtmlEncodedString Description { get; private set; }

        /// <summary>
        /// Optional image shown in the pin modal.
        /// </summary>
        public MediaWithCrops? Image { get; private set; }

        /// <summary>
        /// CTA target shown on the pin modal. Supports internal or external URLs.
        /// </summary>
        public string? JobSearchUrl { get; private set; }

        /// <summary>
        /// Drives pin colour on the frontend. Default values: Main Site, Academy, Hybrid Location.
        /// </summary>
        public string? LocationType { get; private set; }
    }
}
