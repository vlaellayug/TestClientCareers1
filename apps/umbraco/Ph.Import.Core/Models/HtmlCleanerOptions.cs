namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Options to configure the <see cref="Services.DefaultHtmlCleaner"/> service
    /// </summary>
    /// <remarks>
    /// You can override these in the PhCreative:HtmlCleaner section of appSettings.json
    /// This needs to be registered in DI in <see cref="Ph.Import.Ats.ComposerCommon"/>
    /// </remarks>
    public class HtmlCleanerOptions
    {
        /// <summary>
        /// Gets the name of the configuration section
        /// </summary>
        public const string ConfigSectionName = "HtmlCleaner";

        /// <summary>
        /// Gets or sets the tags that should be unwrapped (removed but content kept)
        /// </summary>
        public string[] TagsToUnwrap { get; set; } =
                ["u", "span", "font", "o", "center", "nobr", "blink", "marquee"];

        /// <summary>
        /// Gets or sets the tags that should be completely removed (including contents)
        /// </summary>
        public string[] TagsToScrub { get; set; } =
          [
              "script", "object", "style", "form", "input", "button", "select", "textarea",
              "embed", "link", "meta", "frame", "frameset", "canvas", "svg", "o:p"
          ];

        /// <summary>
        /// A whitelist of attributes that are NOT stripped from content. The rest will be.
        /// Applies to all elements.
        /// </summary>
        public string[] AttributesToKeep { get; set; } =
            ["href", "src", "alt", "title", "aria-*", "role", "data-*", "target", "rel"];

        /// <summary>
        /// Additional attributes to keep for specific tags (e.g. width/height on img/iframe).
        /// Key is the tag name (e.g. "img", "iframe").
        /// </summary>
        public Dictionary<string, string[]> TagAttributeAllowList { get; set; } =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["img"] = ["width", "height"],
                ["iframe"] = ["width", "height", "allow", "allowfullscreen", "frameborder", "loading", "referrerpolicy"],
                ["video"] = ["src", "width", "height", "controls", "autoplay", "muted", "loop", "playsinline", "poster", "preload"],
                ["source"] = ["src", "type"],
                ["td"] = ["colspan", "rowspan"],
                ["th"] = ["colspan", "rowspan", "scope"]
            };

        /// <summary>
        /// Gets the heading tags that are replaced with <see cref="PreferredHeadingTag"/> when set
        /// </summary>
        public string[] HeadingTagsToReplace { get; set; } = ["h1", "h2", "h5"];

        /// <summary>
        /// When set replaces the <see cref="HeadingTagsToReplace"/> with the heading tag you set
        /// </summary>
        public string PreferredHeadingTag { get; set; } = "h3";

        /// <summary>
        /// Replaces inline-only divs with paragraph tags; container divs are unwrapped
        /// </summary>
        public bool ReplaceDivsWithParagraphs { get; set; } = true;

        /// <summary>
        /// Attempts to fix tag nesting
        /// </summary>
        public bool FixNestedTags { get; set; } = true;

        /// <summary>
        /// Removes empty paragraph tags eg. <p></p> or <p>   </p>
        /// </summary>
        public bool StripEmptyParagraphs { get; set; } = true;

        /// <summary>
        /// Removes empty heading tags eg. <h3></h3> or <h3>   </h3>
        /// </summary>
        public bool StripEmptyHeadings { get; set; } = true;

        /// <summary>
        /// Strips off trailing BR tags
        /// </summary>
        public bool StripTrailingBreaks { get; set; } = true;

        /// <summary>
        /// Removes duplicate whitespace characters
        /// </summary>
        public bool CompactWhitespace { get; set; } = true;

        /// <summary>
        /// When set it will use the Umbraco <see cref="Umbraco.Cms.Core.Security.IHtmlSanitizer"/> library to further sanitize the HTML
        /// </summary>
        public bool SanitizeHtml { get; set; } = true;

        /// <summary>
        /// Controls how &lt;br&gt; tags are handled during cleaning.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="BreakHandling.Preserve"/> so that
        /// meaningful line breaks from third-party content are not lost.
        /// </remarks>
        public BreakHandling BreakHandling { get; set; } = BreakHandling.Preserve;
    }

    /// <summary>
    /// Controls how &lt;br&gt; elements are handled during HTML cleaning.
    /// </summary>
    /// <remarks>
    /// Use <see cref="Preserve"/> when line breaks are meaningful to the content,
    /// such as job adverts, addresses, or formatted text from third-party systems.
    ///
    /// Use <see cref="SplitParagraphs"/> when a &lt;br&gt; inside a paragraph should be
    /// treated as a paragraph separator rather than a simple line break.
    ///
    /// Use <see cref="ReplaceWithSpace"/> when line breaks are not important and the
    /// content should be flattened into normal flowing text.
    /// </remarks>
    public enum BreakHandling
    {
        /// <summary>
        /// Leaves &lt;br&gt; elements unchanged.
        /// </summary>
        /// <remarks>
        /// This is the safest option when imported HTML relies on line breaks for formatting.
        /// Example:
        /// <code>
        /// Line 1&lt;br&gt;Line 2
        /// </code>
        /// remains unchanged.
        /// </remarks>
        Preserve = 0,

        /// <summary>
        /// Converts &lt;br&gt; elements inside paragraph tags into separate paragraphs.
        /// </summary>
        /// <remarks>
        /// This is useful when a line break is really being used as a paragraph separator.
        /// For example:
        /// <code>
        /// &lt;p&gt;First line&lt;br&gt;Second line&lt;/p&gt;
        /// </code>
        /// may become:
        /// <code>
        /// &lt;p&gt;First line&lt;/p&gt;&lt;p&gt;Second line&lt;/p&gt;
        /// </code>
        /// Any remaining &lt;br&gt; elements not converted during the split process are removed.
        /// This option can be harder to apply correctly when the &lt;br&gt; is nested inside
        /// inline formatting elements such as &lt;strong&gt; or &lt;span&gt;.
        /// </remarks>
        SplitParagraphs = 1,

        /// <summary>
        /// Removes &lt;br&gt; elements and replaces them with a single space.
        /// </summary>
        /// <remarks>
        /// This option flattens the content into a single flow of text.
        /// For example:
        /// <code>
        /// Line 1&lt;br&gt;Line 2
        /// </code>
        /// becomes:
        /// <code>
        /// Line 1 Line 2
        /// </code>
        /// Use this when preserving visual line breaks is not important.
        /// </remarks>
        ReplaceWithSpace = 2
    }
}
