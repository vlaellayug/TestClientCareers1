using Ph.ContentApi.Contracts.Attributes;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Sharing
{
    /// <summary>
    /// Used to define social share content and settings
    /// </summary>
    [SwaggerSchema]
    public class SocialShareSettings
    {
        public SocialShareSettings(StandardContentModelBase content, ShareOptions? options = null)
        {
            var siteSettings = content.SiteSettings();
            TwitterUsername = siteSettings.TwitterUsername;
            var fullUrl = content.Url(mode: UrlMode.Absolute);
            Url = fullUrl;

            if (content.IsDocumentType("job"))
            {
                EmailText = string.Format("I found this great job opportunity on {0} - {1}\n\n{2}", siteSettings.SiteName, fullUrl, content?.Parent?.Parent?.Url(mode: UrlMode.Absolute));
            }
            else
            {
                EmailText = string.Format("I found this great article on {0} - {1}", siteSettings.SiteName, fullUrl);
            }


            Title = content?.Heading.ToString() ?? content?.Name ?? string.Empty;
        }

        /// <summary>
        /// Gets the encoded URL to share
        /// </summary>
        public string Url { get; protected set; }

        /// <summary>
        /// Gets the encoded title to share
        /// </summary>
        public string Title { get; protected set; }

        /// <summary>
        /// Gets the Twitter username
        /// </summary>
        public string TwitterUsername { get; protected set; }

        /// <summary>
        /// Gets the encoded email text
        /// </summary>
        public string? EmailText { get; protected set; }

    }
}
