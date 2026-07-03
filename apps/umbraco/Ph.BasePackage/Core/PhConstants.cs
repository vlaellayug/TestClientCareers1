using Umbraco.Cms.Core;

namespace Ph.BasePackage.Core
{
    /// <summary>
    /// Carved in stone stuff
    /// </summary>
    public static class PhConstants
    {
        public static class Caching
        {
            public const string PhDataDirectory = "../PhData";

            public const string OldPhDataDirectory = "PhData";
        }

        /// <summary>
        /// Property aliases for content
        /// </summary>
        public static class Content
        {
            /// <summary>
            /// Gets the raw node name field (eg. for examine searches or Umbraco.Field)
            /// </summary>
            public const string NodeName = "nodeName";

            /// <summary>
            /// Gets the Site settings document alias
            /// </summary>
            public const string SiteSettings = "siteSettings";

            /// <summary>
            /// Gets the Hide from sitemap property alias
            /// </summary>
            public const string HideFromSitemap = "hideFromSitemap";

            /// <summary>
            /// Gets the Disable delete checkbox property alias
            /// </summary>
            public const string DisableDelete = "disableDelete";

            /// <summary>
            /// Gets the Do not index checkbox  property alias
            /// </summary>
            public const string DoNotIndex = "doNotIndex";

            /// <summary>
            /// Gets the Display Date property alias eg. Blogs
            /// </summary>
            public const string DisplayDate = "displayDate";

            /// <summary>
            /// Gets the Start Date property alias
            /// </summary>
            public const string StartDate = "startDate";

            /// <summary>
            /// Gets the End Date property alias (eg. events)
            /// </summary>
            public const string EndDate = "endDate";

            /// <summary>
            /// Gets the Summary text property alias
            /// </summary>
            public const string Summary = "summary";

            /// <summary>
            /// Gets the Main image property alias
            /// </summary>
            public const string Image = "image";

            /// <summary>
            /// Gets the Main mobile image property alias
            /// </summary>
            public const string MobileImage = "mobileImage";

            /// <summary>
            /// Gets the Mast Image property alias
            /// </summary>
            public const string MastImage = "mastImage";

            /// <summary>
            /// Gets the Mast Mobile Image property alias
            /// </summary>
            public const string MastMobileImage = "mastMobileImage";

            /// <summary>
            /// Gets the mast Strapline text property alias
            /// </summary>
            public const string MastStrapline = "mastStrapline";

            /// <summary>
            /// Gets the Browser title property alias
            /// </summary>
            public const string MetaTitle = "metaTitle";

            /// <summary>
            /// Gets the Meta Description property alias
            /// </summary>
            public const string MetaDescription = "metaDescription";

            /// <summary>
            /// Gets the Meta keywords property alias
            /// </summary>
            public const string MetaKeywords = "metaKeywords";

            /// <summary>
            /// Gets the nested content blocks alias
            /// </summary>
            public const string ContentBlocks = "contentBlocks";

            /// <summary>
            /// Gets the global nested content blocks alias added at bottom
            /// </summary>
            public const string ContentBlocksGlobal = "contentBlocksGlobal";

            /// <summary>
            /// Gets the widgets picker property alias
            /// </summary>
            public const string Widgets = "widgets";

            /// <summary>
            /// Gets the main page title property alias
            /// </summary>
            public const string Title = "title";

            /// <summary>
            /// Gets the main page heading property alias
            /// </summary>
            public const string Heading = "heading";

            /// <summary>
            /// Gets the eyebrow text property alias
            /// </summary>
            public const string EyebrowText = "eyebrowText";

            /// <summary>
            /// Gets the sub title property alias
            /// </summary>
            public const string SubTitle = "subTitle";

            /// <summary>
            /// Gets the main page rich-text content property alias
            /// </summary>
            public const string BodyText = "bodyText";

            /// <summary>
            /// Picker for "thank you" pages property alias
            /// </summary>
            public const string SuccessPage = "successPage";

            /// <summary>
            /// Gets the embedded custom script blocks alias
            /// </summary>
            public const string EmbeddedScripts = "embeddedScripts";

            /// <summary>
            /// Gets the intro rich-text content property alias
            /// </summary>
            public const string IntroText = "introText";

            /// <summary>
            /// Gets the blog text block content property alias
            /// </summary>
            public const string BlogTextBlock = "blogTextBlock";

            /// <summary>
            /// Gets the HTML Link picker content property alias
            /// </summary>
            public const string Link = "link";

            /// <summary>
            /// Gets the plain text property alias
            /// </summary>
            public const string Text = "text";

            /// <summary>
            /// Gets the Anchor ID property alias
            /// </summary>
            public const string AnchorID = "anchorID";

            /// <summary>
            /// Gets the dark mode property alias
            /// </summary>
            public const string DarkMode = "darkMode";

            /// <summary>
            /// Gets the property alias used to denote content should be personalised
            /// </summary>
            public const string Personalise = "personalise";

            /// <summary>
            /// Gets the property alias used for embedded 3rd party video URLs
            /// </summary>
            public const string VideoUrl = "videoURL";

            /// <summary>
            /// Gets the property alias used to denote layout is reversed
            /// </summary>
            public const string ReverseLayout = "reverseLayout";

            /// <summary>
            /// Gets the alias of the boolean property used to denote the heading is hidden
            /// </summary>
            public const string HideHeading = "hideHeading";

            /// <summary>
            /// Gets the property alias for align centre option
            /// </summary>
            public const string AlignCentre = "alignCentre";

            /// <summary>
            /// Gets the background image property alias
            /// </summary>
            public const string BackgroundImage = "backgroundImage";

            /// <summary>
            /// Gets the background color property alias
            /// </summary>
            public const string BackgroundColor = "backgroundColor";

            /// <summary>
            /// Gets the mast padding property alias
            /// </summary>
            public const string MastPadding = "mastPadding";

            /// <summary>
            /// Gets the mobile background image property alias
            /// </summary>
            public const string MobileBackgroundImage = "mobileBackgroundImage";

            /// <summary>
            /// Gets the GUID for the homepage
            /// </summary>
            /// <remarks>
            /// Whilst using a hardcoded GUID is risky, in most cases it should never change and there are a few edge cases were we need it
            /// </remarks>
            public static readonly Guid HomePageKey = new("4ca53f2a-268c-4c79-bf32-69902955b93e");

            /// <summary>
            /// Gets the property alias for content alignment
            /// </summary>
            public const string ContentAlignment = "contentAlignment";

            /// <summary>
            /// Gets the property alias for centre option
            /// </summary>
            public const string Centre = "centre";

            /// <summary>
            /// Gets the property alias for left option
            /// </summary>
            public const string Left = "left";

            /// <summary>
            /// Gets the CultureHQ stories picker property alias
            /// </summary>
            public const string Stories = "stories";

            /// <summary>
            /// Gets the property alias for the "show as a carousel" toggle
            /// </summary>
            public const string ShowAsCarousel = "showAsCarousel";

            /// <summary>
            /// Column layout property alias for blocks that support it (eg. blog posts, CultureHQ stories)
            /// </summary>
            public const string ColumnLayout = "columnLayout";

            /// <summary>
            /// Gets the CultureHQ single-story picker property alias (RTE Employee Story block)
            /// </summary>
            public const string StoryId = "storyId";
        }

        /// <summary>
        /// Common search aliases
        /// </summary>
        public static class Search
        {
            /// <summary>
            /// The external examine index set
            /// </summary>
            public const string ExternalIndex = Constants.UmbracoIndexes.ExternalIndexName;
        }

        /// <summary>
        /// Happydance config
        /// </summary>
        public static class Happydance
        {
            /// <summary>
            /// The key added to the Happydance header for some API requests
            /// </summary>
            public const string HeaderKey = "34861a3d-1810-4621-90e3-5c6f306f55d8";
        }
    }
}