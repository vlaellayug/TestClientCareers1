using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Ph.Modules.Locations;
using Ph.Modules.Teams;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks.ContentRepository
{
    [PublishedModel("itemTestimonialCard")]
    public class TestimonialCard : PublishedContentModel
    {
        public TestimonialCard(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        [Required]
        public IHtmlEncodedString Quotation => this.Value<IHtmlEncodedString>("quotation") ?? EmptyHtmlEncodedString.Value;

        public string? Author => this.Value<string>("author");

        public string? Title => this.Value<string>("title");

        [Crop(CropSize.Square_56x56, CropDevice.All)]
        public MediaWithCrops? Image => this.Value<MediaWithCrops>("image");

        public bool ReverseLayout => this.Value<bool>("reverseLayout");

        public IEnumerable<TeamSummary>? Teams => this.Value<IEnumerable<IPublishedContent>>("teams")?.Cast<Team>().Select(x => new TeamSummary(x));

        public IEnumerable<LocationSummary>? Locations => this.Value<IEnumerable<IPublishedContent>>("locations")?.Cast<Location>().Select(x => new LocationSummary(x));
    }
}
