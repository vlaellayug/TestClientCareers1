using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Exposes related content maps for content that can be automatically related to blog posts.
    /// </summary>
    public interface IRelatedContentMaps
    {
        IReadOnlyDictionary<string, IPublishedContent?> LocationPageMap { get; }

        IReadOnlyDictionary<string, IPublishedContent?> TeamPageMap { get; }
    }
}
