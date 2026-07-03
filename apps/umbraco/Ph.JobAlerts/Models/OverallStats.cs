namespace Ph.JobAlerts.Models
{
    /// <summary>
    /// Represents stats about the overall alerts
    /// </summary>
    public sealed class OverallStats
    {
        /// <summary>
        /// Get the number of active subscribers
        /// </summary>
        public int ActiveCount { get; set; }

        /// <summary>
        /// Get the number of inactive subscribers
        /// </summary>
        public int InactiveCount { get; set; }

        /// <summary>
        /// Get the total emails ever sent
        /// </summary>
        public int EmailsSent { get; set; }

        /// <summary>
        /// Get the total of emails failed
        /// </summary>
        public int EmailsFailed { get; set; }

        /// <summary>
        /// The date the last email was sent
        /// </summary>
        public DateTime? LastSendDate { get; set; }
    }
}
