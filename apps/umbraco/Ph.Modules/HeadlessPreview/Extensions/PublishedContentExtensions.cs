using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

namespace Ph.Modules.HeadlessPreview.Extensions
{
    /// <summary>
    /// Extension methods for <see cref="IPublishedContent"/> related to preview functionality.
    /// </summary>
    public static class PublishedContentExtensions
    {
        /// <summary>
        /// Builds the URL path for a content node, including unpublished content.
        /// This method uses the preview cache (includePreview: true) to get routes
        /// for content that hasn't been published yet.
        /// </summary>
        /// <param name="publishedContent">The content node.</param>
        /// <param name="umbracoContextFactory">The Umbraco context factory.</param>
        /// <param name="culture">The culture code (e.g., "en-US"). Pass empty string for default culture.</param>
        /// <returns>The URL path without leading slash (e.g., "about-us/team").</returns>
        /// <exception cref="InvalidOperationException">Thrown when content cache or route is unavailable.</exception>
        public static string BuildPathForUnpublishedNode(this IPublishedContent publishedContent, IUmbracoContextFactory umbracoContextFactory, string? culture)
        {
            using var contextReference = umbracoContextFactory.EnsureUmbracoContext();

            var contentCache = contextReference.UmbracoContext.Content ?? throw new InvalidOperationException("Content cache is null");

            // The structure of route is: rootNodeId/urlSegment1/urlSegment2/...
            // The first parameter (true) enables preview mode to include unpublished content
            var route = contentCache.GetRouteById(true, publishedContent.Id, culture) ?? throw new InvalidOperationException($"Route is null for content id '{publishedContent.Id}'");

            // Extract the path portion after the root node ID
            var slashIndex = route.IndexOf('/');
            if (slashIndex < 0)
                return string.Empty;

            var path = route[(slashIndex + 1)..];
            return path.TrimStart('/');
        }
    }
}
