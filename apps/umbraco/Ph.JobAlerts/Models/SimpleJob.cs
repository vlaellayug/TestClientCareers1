namespace Ph.JobAlerts.Models
{
    /// <summary>
    /// Represents a simplified job model to be used when generating alerts
    /// </summary>
    public sealed class SimpleJob
    {
        /// <summary>
        /// Get or set the job title
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Get or set the absolute URL of the job
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Get or set the location information to display
        /// </summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>
        /// Get or set a short summary of the job
        /// </summary>
        public string Summary { get; set; } = string.Empty;

        /// <summary>
        /// Get or set the team the job belongs to
        /// </summary>
        public string Team { get; set; } = string.Empty;

        public override string ToString()
        {
            return $"{Title}: {Location}, {Team}, {Url}";
        }
    }
}
