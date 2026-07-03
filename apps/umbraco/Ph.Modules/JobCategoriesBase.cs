using System.Text.Json.Serialization;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Abstract class for an item with ATS categories (eg. <see cref="Locations.Location"/> or <see cref="Teams.Team"/>)
    /// </summary>
    public abstract class JobCategoriesBase : StandardContentWithBlocksModelBase
    {
        protected JobCategoriesBase(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the maximum number of jobs to display (set on the parent listing page)
        /// </summary>
        public virtual int MaxJobs => this.Parent != null ? this.Parent.Value<int>("maxJobs", fallback: Fallback.ToAncestors) : 5;

        /// <summary>
        /// Gets any associated parent categories (eg. Countries)
        /// </summary>
        /// <returns></returns>
        public abstract IEnumerable<string> AssociatedParentCategories { get; }

        /// <summary>
        /// The category name(s) associated with this page
        /// </summary>
        public abstract IEnumerable<string> AssociatedCategories { get; }

        /// <summary>
        /// Gets any video for the summary
        /// </summary>
        public string? SummaryVideo => this.Value<string>("summaryVideo", fallback: Fallback.ToLanguage);

        /// <summary>
        /// Gets whether there is a video URL set
        /// </summary>
        [JsonIgnore]
        public bool HasSummaryVideo => !string.IsNullOrEmpty(this.SummaryVideo);

        /// <summary>
        /// Gets any content blocks designed to be shown on associated job
        /// </summary>
        public BlockListModel JobContentBlocks => this.Value<BlockListModel>("jobContentBlocks") ?? new BlockListModel(new List<BlockListItem>());

        /// <summary>
        /// Gets whether there are any job content blocks to show
        /// </summary>
        [JsonIgnore]
        public bool HasJobContentBlocks => this.JobContentBlocks != null && this.JobContentBlocks != BlockListModel.Empty && this.JobContentBlocks.Any();
    }
}
