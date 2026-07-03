namespace Ph.ContentApi.Contracts.Models
{
    /// <summary>
    /// Standard API response wrapper for content requests.
    /// </summary>
    public class ApiContent
    {
        /// <summary>
        /// Content unique identifier.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Content name/title.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Content type alias.
        /// </summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>
        /// Content creation date.
        /// </summary>
        public DateTime CreateDate { get; set; }

        /// <summary>
        /// Content last update date.
        /// </summary>
        public DateTime UpdateDate { get; set; }

        /// <summary>
        /// Content route information.
        /// </summary>
        public RouteInfo? Route { get; set; }

        /// <summary>
        /// Content properties.
        /// </summary>
        public Dictionary<string, object?> Properties { get; set; } = [];

        /// <summary>
        /// Culture-specific routes (for multi-language sites).
        /// </summary>
        public Dictionary<string, CultureInfo>? Cultures { get; set; }
    }

    /// <summary>
    /// Route information for content items.
    /// </summary>
    public class RouteInfo
    {
        /// <summary>
        /// The URL path for this content item.
        /// </summary>
        public string Path { get; set; } = string.Empty;
    }

    /// <summary>
    /// Culture-specific information for multi-language content.
    /// </summary>
    public class CultureInfo
    {
        /// <summary>
        /// The culture-specific path for this content item.
        /// </summary>
        public string Path { get; set; } = string.Empty;
    }
}