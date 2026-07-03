using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Represents a job location
    /// </summary>
    public class JobLocation
    {
        /// <summary>
        /// City name
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Region/state name
        /// </summary>
        public string? Region { get; set; }

        /// <summary>
        /// Country name
        /// </summary>
        public string? Country { get; set; }

        /// <summary>
        /// ISO country code
        /// </summary>
        public string? CountryCode { get; set; }

        /// <summary>
        /// Creates a JobLocation from an Azure JobLocation model
        /// </summary>
        public static JobLocation FromJobLocation(AzureJobLocation location)
        {
            return new JobLocation
            {
                City = location.City,
                Region = location.Region,
                Country = location.Country,
                CountryCode = location.CountryCode
            };
        }
    }
}
