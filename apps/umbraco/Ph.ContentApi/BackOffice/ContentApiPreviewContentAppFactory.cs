using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.Membership;

namespace Ph.ContentApi.BackOffice
{
    /// <summary>
    /// Content App factory that adds the "API Preview" tab to content nodes.
    /// Shows the ContentApi JSON response for the current content item.
    /// </summary>
    public sealed class ContentApiPreviewContentAppFactory : IContentAppFactory
    {
        /// <summary>
        /// User group aliases that are allowed to see this content app.
        /// Add more aliases to grant access to additional roles.
        /// </summary>
        private static readonly string[] AllowedUserGroups = ["admin", "sensitiveData"];

        /// <summary>
        /// Content type aliases that should NOT show this content app.
        /// These are typically non-page content types that aren't accessed via the public API.
        /// </summary>
        private static readonly string[] ExcludedContentTypes = [ "widgetFolder", "contentRepository" ];

        public ContentApp? GetContentAppFor(object source, IEnumerable<IReadOnlyUserGroup> userGroups)
        {
            // Only show for users in allowed groups
            if (!userGroups.Any(g => AllowedUserGroups.Contains(g.Alias, StringComparer.OrdinalIgnoreCase)))
            {
                return null;
            }

            // Only show for saved content (not new items)
            if (source is not IContent content || content.Id == 0)
            {
                return null;
            }

            // Don't show for element types
            if (content.ContentType.IsElement)
            {
                return null;
            }

            // Don't show for excluded content types
            if (ExcludedContentTypes.Contains(content.ContentType.Alias, StringComparer.OrdinalIgnoreCase))
            {
                return null;
            }

            return new ContentApp
            {
                Alias = "phContentApiPreview",
                Name = "API Preview",
                Icon = "icon-code",
                View = "/App_Plugins/Ph.ContentApiPreview/ContentApiPreview.html",
                Weight = -40,
                Active = true
            };
        }
    }
}
