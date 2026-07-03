using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.Modules.Services
{
    /// <summary>
    /// Custom datasource for loading tags to populate a read-only tag picker. Inherit from this to use.
    /// </summary>
    /// <remarks>
    /// Note the Contentment Tag source doesn't work (probably due to ignoring culture)
    /// See https://github.com/leekelleher/umbraco-contentment/blob/develop/docs/editors/data-list.md
    /// </remarks>
    public abstract class TagDataSourceBase : IDataListSource
    {
        // we use lazy to ensure our composer has run first
        private readonly Lazy<ITagService> tagService;
        private readonly Lazy<IVariationContextAccessor> variationContextAccessor;

        public TagDataSourceBase(Lazy<ITagService> tagService, Lazy<IVariationContextAccessor> variationContextAccessor)
        {
            this.tagService = tagService;
            this.variationContextAccessor = variationContextAccessor;
        }

        /// <summary>
        /// Gets the name of the tag data source
        /// </summary>
        public abstract string Name { get; }

        /// <summary>
        /// Gets the description
        /// </summary>
        public abstract string Description { get; }

        /// <summary>
        /// Gets the icon to display
        /// </summary>
        public virtual string Icon => "icon-tag";

        public virtual OverlaySize OverlaySize => OverlaySize.Small;

        public virtual Dictionary<string, object> DefaultValues => [];

        public virtual IEnumerable<ConfigurationField> Fields => [];

        public virtual string Group => string.Empty;

        /// <summary>
        /// Gets the name of the tag group to use
        /// </summary>
        public abstract string TagGroup { get; }

        /// <summary>
        /// Gets the list of tags for current culture
        /// </summary>
        public virtual IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            var culture = this.variationContextAccessor.Value.VariationContext?.Culture;

            var tags = this.tagService.Value.GetAllContentTags(group: TagGroup, culture: culture);

            return tags.Select(t => new DataListItem()
            {
                Name = t.Text,
                Value = t.Text,
                Description = $"{t.Text} ({t.NodeCount})"
            });
        }
    }
}
