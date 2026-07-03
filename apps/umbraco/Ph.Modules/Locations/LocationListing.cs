using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Locations
{
    /// <summary>
    /// Represents a listing page that lists all child <see cref="Location"/> pages
    /// </summary>
    public sealed class LocationListing : StandardContentWithBlocksModelBase
    {
        public LocationListing(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public int MaxJobs => this.Value<int>("maxJobs");
    }
}