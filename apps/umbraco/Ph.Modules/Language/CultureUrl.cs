using System.Text.Json.Serialization;

namespace Ph.Modules.Language
{
    /// <summary>
    /// Represents a language with culture and URL.
    /// </summary>
    public sealed class CultureUrl
    {
        /// <summary>
        /// The culture string eg. en-GB
        /// </summary>

        [JsonPropertyName("culture")]
        public string? Culture { get; set; } = "en";

        /// <summary>
        /// The URL
        /// </summary>
        [JsonPropertyName("url")]
        public string Url { get; set; } = "#";

        /// <summary>
        /// Gets the short name eg. GB
        /// </summary>
        [JsonPropertyName("name")]
        public string Name
        {
            get
            {
                if (string.IsNullOrEmpty(this.Culture))
                {
                    this.Culture = "en";
                }

                return this.Culture.ToUpper();
            }
        }

        /// <summary>
        /// Gets the name to display
        /// </summary>
        [JsonPropertyName("displayName")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets whether this is the currently selected page
        /// </summary>
        [JsonPropertyName("current")]
        public bool Current { get; set; }

        /// <summary>
        /// Gets the SVG icon path (if there is one!)
        /// </summary>
        [JsonPropertyName("icon")]
        public string Icon => $"/images/{this.Name}-flag.svg";
    }

}
