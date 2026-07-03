using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// Gets any social link URLs
    /// </summary>
    [SwaggerSchema]
    public sealed class SocialLinks
    {
        public SocialLinks(IPublishedElement content, IPublishedValueFallback publishedValueFallback)
        {
            TwitterPage = content.Value<string>("twitterPage");
            FacebookPage = content.Value<string>("facebookPage");
            LinkedInPage = content.Value<string>("linkedInPage");
            InstagramPage = content.Value<string>("instagramPage");
            YouTubePage = content.Value<string>("youTubePage");
            GlassdoorPage = content.Value<string>("glassdoorPage");
            TiktokPage = content.Value<string>("tiktokPage");
        }

        /// <summary>
        /// Get the Twitter page URL
        /// </summary>
        public string? TwitterPage { get; private set; }

        /// <summary>
        /// Get the Facebook page URL
        /// </summary>
        public string? FacebookPage { get; private set; }

        /// <summary>
        /// Get the LinkedIn page URL
        /// </summary>
        public string? LinkedInPage { get; private set; }

        /// <summary>
        /// Get the Instagram page URL
        /// </summary>
        public string? InstagramPage { get; private set; }

        /// <summary>
        /// Get the YouTube page URL
        /// </summary>
        public string? YouTubePage { get; private set; }

        /// <summary>
        /// Get the Glassdoor page URL
        /// </summary>
        public string? GlassdoorPage { get; private set; }

        /// <summary>
        /// Get the Tiktok page URL
        /// </summary>
        public string? TiktokPage { get; private set; }
    }
}