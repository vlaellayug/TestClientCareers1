using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Contracts.Extensions
{
    /// <summary>
    /// Helper class for creating RouteInfo objects consistently across the ContentApi module.
    /// </summary>
    public static class RouteInfoHelper
    {
        /// <summary>
        /// Creates route information for a published content item.
        /// </summary>
        /// <param name="content">The published content to create route info for.</param>
        /// <returns>RouteInfo object or null if content has no URL.</returns>
        public static RouteInfo? CreateRouteInfo(IPublishedContent content)
        {
            var url = content.Url();
            if (string.IsNullOrEmpty(url))
                return null;

            return new RouteInfo
            {
                Path = url
            };
        }

        /// <summary>
        /// Creates route information for a Link object, handling both internal and external links.
        /// </summary>
        /// <param name="link">The Link object to create route info for.</param>
        /// <returns>RouteInfo object or null if link has no URL.</returns>
        public static RouteInfo? CreateRouteInfo(Link link)
        {
            var url = link.Url;
            if (string.IsNullOrEmpty(url))
                return null;

            // For external links, create a simple route info
            if (link.Type == LinkType.External)
            {
                return new RouteInfo
                {
                    Path = url
                };
            }

            // For internal links, try to get the published content to find the start item
            if (link.Type == LinkType.Content && link.Content != null)
            {
                return new RouteInfo
                {
                    Path = url
                };
            }

            // Fallback for other link types
            return new RouteInfo
            {
                Path = url
            };
        }
    }
}