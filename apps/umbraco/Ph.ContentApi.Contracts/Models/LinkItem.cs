using Ph.ContentApi.Contracts.Attributes;

namespace Ph.ContentApi.Contracts.Models
{
    /// <summary>
    /// Represents a processed link item from Umbraco Link
    /// </summary>
    [SwaggerSchema]
    public class LinkItem
    {
        /// <summary>
        /// Gets or sets the route information of the link
        /// </summary>
        public RouteInfo? Route { get; set; }

        /// <summary>
        /// Gets or sets the query string portion of the URL
        /// </summary>
        public string? QueryString { get; set; }

        /// <summary>
        /// Gets or sets the title/text of the link
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the target attribute (e.g., "_blank", "_self")
        /// </summary>
        public string? Target { get; set; }

        /// <summary>
        /// Gets or sets the destination ID (UDI) if linking to internal content
        /// </summary>
        public string? DestinationId { get; set; }

        /// <summary>
        /// Gets or sets the destination type (Internal, External, etc.)
        /// </summary>
        public string DestinationType { get; set; } = string.Empty;


        /// <summary>
        /// Gets or sets the link type
        /// </summary>
        public string LinkType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the button type for this link (e.g. "primary"); omitted from output when null.
        /// </summary>
        public string? ButtonType { get; set; }
    }
}