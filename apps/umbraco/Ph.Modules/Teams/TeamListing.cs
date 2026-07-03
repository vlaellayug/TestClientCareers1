using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Teams
{
    /// <summary>
    /// Represents a listing page that lists all child <see cref="Team"/> pages
    /// </summary>
    public sealed class TeamListing : StandardContentWithBlocksModelBase
    {
        public TeamListing(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public int MaxJobs => this.Value<int>("maxJobs");

        public string? ColumnCount => this.Value<string>("columnCount");
    }
}