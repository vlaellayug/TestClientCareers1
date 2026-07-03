namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Default settings that are used by the Pagination Helper. 
    /// </summary>
    /// <remarks>
    /// These should be overriden in appSettings.json if you need to change them globally
    /// </remarks>
    public sealed class PaginationConfig
    {
        public const string ConfigSectionName = "Pagination";

        public PaginationConfig()
        {
            PrevText = "<svg class=\"icon-sprite\" aria-hidden=\"true\"><use xlink:href=\"/images/sprite.svg#arrow-left\"></use></svg>";
            NextText = "<svg class=\"icon-sprite\" aria-hidden=\"true\"><use xlink:href=\"/images/sprite.svg#arrow-right\"></use></svg>";
            ActiveCssClass = "active";
            PagingCssClass = "pagination justify-content-center";
            PrevCssClass = "prev";
            NextCssClass = "next";
            DisabledCssClass = "disabled";
            Window = 4;
            OuterHtmlStart = null;
            OuterHtmlEnd = null;
        }

        /// <summary>
        /// Get or set how many pages either side of the "window" are shown before an elipsis is added
        /// </summary>
        public int Window { get; set; } = 4;

        /// <summary>
        /// Get or set whether to always show the previous and next links or to hide them when there aren't any
        /// </summary>
        public bool AlwaysShowPrevAndNext { get; set; }

        /// <summary>
        /// Whether to render First/Last links (with ellipses when gaps exist). Defaults to true.
        /// </summary>
        public bool ShowFirstLast { get; set; } = true;

        /// <summary>
        /// Get or set the text for the previous link. This can include HTML.
        /// </summary>
        public string PrevText { get; set; }

        /// <summary>
        /// Get or set the text for the next link. This can include HTML.
        /// </summary>
        public string NextText { get; set; }

        /// <summary>
        /// Get or set the CSS class used for active (selected) items
        /// </summary>
        public string ActiveCssClass { get; set; }

        /// <summary>
        /// Get or set the CSS class added to the main UL
        /// </summary>
        public string PagingCssClass { get; set; }

        /// <summary>
        /// Get or set the CSS class added to previous links
        /// </summary>
        public string PrevCssClass { get; set; }

        /// <summary>
        /// Get or set the CSS class added to next links
        /// </summary>
        public string NextCssClass { get; set; }

        /// <summary>
        /// Get or set the CSS class added to disabled next/previous links
        /// </summary>
        public string DisabledCssClass { get; set; }

        /// <summary>
        /// Get or set the name of the anchor to link to (without the "#")
        /// </summary>
        public string? Anchor { get; set; }

        /// <summary>
        /// Get or set any HTML added before the opening UL
        /// </summary>
        public string? OuterHtmlStart { get; set; }

        /// <summary>
        /// Get or set any HTML added after the closing UL
        /// </summary>
        public string? OuterHtmlEnd { get; set; }

        /// <summary>
        /// Gets or sets the page parameter name
        /// </summary>
        public string PageParameterName { get; set; } = "page";

        /// <summary>
        /// Get or set the query string parameters to ignore eg. "page"
        /// </summary>
        public IEnumerable<string> QueryStringParamsToIgnore { get; set; } = ["page"];
    }
}