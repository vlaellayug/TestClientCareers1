using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// Maps an Umbraco <see cref="Link"/> to a Content API <see cref="LinkItem"/>.
    /// Shared by <see cref="LinkValueProcessor"/> and <see cref="EnhancedLinkValueProcessor"/>.
    /// </summary>
    internal static class LinkItemMapper
    {
        /// <summary>Creates a <see cref="LinkItem"/> from an Umbraco <see cref="Link"/>.</summary>
        public static LinkItem Map(Link link)
        {
            return new LinkItem
            {
                Route = RouteInfoHelper.CreateRouteInfo(link),
                QueryString = link.Url?.Contains('?') ?? false ? link.Url?.Split('?')[1] : null,
                Title = link.Name ?? string.Empty,
                Target = link.Target ?? "_self",
                DestinationId = link.Udi?.ToString(),
                DestinationType = link.Type.ToString(),
                LinkType = link.Type.ToString()
            };
        }
    }
}
