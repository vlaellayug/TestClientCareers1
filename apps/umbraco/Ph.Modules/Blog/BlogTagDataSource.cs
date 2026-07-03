using Ph.Modules.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;

namespace Ph.Modules.Blog
{
    /// <summary>
    /// Custom datasource for loading tags for the blog to populate a read-only tag picker
    /// </summary>
    /// <remarks>
    /// Note the Contentment Tag source doesn't work (probably due to ignoring culture)
    /// Inherit from the <see cref="TagDataSourceBase"/> which does most of the work.
    /// </remarks>
    public sealed class BlogTagDataSource : TagDataSourceBase
    {
        public BlogTagDataSource(Lazy<ITagService> tagService, Lazy<IVariationContextAccessor> variationContextAccessor) : base(tagService, variationContextAccessor)
        {
        }

        /// <summary>
        /// Gets the name of the tag data source
        /// </summary>
        public override string Name => "Blog Tags";

        /// <summary>
        /// Gets the description of the tag data source
        /// </summary>
        public override string Description => "A list of tags from the Blog";

        /// <summary>
        /// Sets the name of the tag group to use
        /// </summary>
        public override string TagGroup => BlogService.TagGroup;
    }
}
