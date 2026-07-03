using Ph.Modules.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;

namespace Ph.Modules.Events.Umbraco
{
    /// <summary>
    /// Custom datasource for loading tags for the event calendar to populate a read-only tag picker
    /// </summary>
    /// <remarks>
    /// Note the Contentment Tag source doesn't work (probably due to ignoring culture)
    /// Inherit from the <see cref="TagDataSourceBase"/> which does most of the work.
    /// </remarks>
    public sealed class EventTagDataSource : TagDataSourceBase
    {
        public EventTagDataSource(Lazy<ITagService> tagService, Lazy<IVariationContextAccessor> variationContextAccessor) : base(tagService, variationContextAccessor)
        {
        }

        /// <summary>
        /// Gets the name of the tag data source
        /// </summary>
        public override string Name => "Event Tags";

        /// <summary>
        /// Gets the description of the tag data source
        /// </summary>
        public override string Description => "A list of tags from the Events calendar";

        /// <summary>
        /// Sets the name of the tag group to use
        /// </summary>
        public override string TagGroup => EventsService.EventsTagGroup;
    }
}
