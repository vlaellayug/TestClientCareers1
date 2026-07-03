namespace Ph.JobsBoard.Models
{
    /// <summary>
    /// Represents a location with structured city/region/country information
    /// </summary>
    public class LocationLinkItem
    {
        /// <summary>
        /// City information with name and URL
        /// </summary>
        public SimpleLink? City { get; set; }

        /// <summary>
        /// Region information with name and URL
        /// </summary>
        public SimpleLink? Region { get; set; }

        /// <summary>
        /// Country information with name and URL
        /// </summary>
        public SimpleLink? Country { get; set; }
    }
}
