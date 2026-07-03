namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Config for content summarisation
    /// </summary>
    /// <remarks>These are defaults that will be overriden by anything in appSettings.json</remarks>
    public sealed class ContentConfig
    {
        public const string ConfigSectionName = "Content";

        /// <summary>
        /// The length (in characters) for auto-generated summaries
        /// </summary>
        public int AutoSummaryLength { get; set; } = 250;

        /// <summary>
        /// The maxiumum file size in bytes that can be uploaded to the Media section
        /// </summary>
        public int MaxMediaFileSizeInBytes { get; set; } = 10485760;

        /// <summary>
        /// A list of doctypes which should not allow previewing
        /// </summary>
        public string[] DisablePreviewDocTypes { get; set; } = [];

        /// <summary>
        /// Disable showing links for no-template or pages in the list of <see cref="DisablePreviewDocTypes"/> except for the ones below
        /// </summary>
        public string[] DisableLinksExceptFor { get; set; } = [];

        /// <summary>
        /// Gets a list of Umbraco property aliases that are used to store social media links
        /// </summary>
        public string[] SocialLinkAliases { get; set; } = [];

        /// <summary>
        /// Gets the possible paths to check for the main site logo image
        /// </summary>
        public string[] LogoPaths = ["/images/logo.svg", "/images/logo.png", "/images/logo.jpg"];
    }
}
