using System.ComponentModel.DataAnnotations;
using Ph.Modules.Locations;
using Ph.Modules.Teams;
using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks.ContentRepository
{
    [PublishedModel("itemFactCard")]
    public sealed class FactCard : PublishedContentModel
    {
        public FactCard(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }
                
        public int? HighlightNumber => this.Value<int?>("highlightNumber", fallback: Fallback.ToDefaultValue, defaultValue: null);

        public string Suffix => this.Value<string>("suffix") ?? string.Empty;

        [Required]
        public string MainText => this.Value<string>("text") ?? string.Empty;

        public string? SubText => this.Value<string>("subText");

        public IEnumerable<TeamSummary>? Teams => this.Value<IEnumerable<IPublishedContent>>("teams")?.Cast<Team>().Select(x => new TeamSummary(x));

        public IEnumerable<LocationSummary>? Locations => this.Value<IEnumerable<IPublishedContent>>("locations")?.Cast<Location>().Select(x => new LocationSummary(x));
    }
}
