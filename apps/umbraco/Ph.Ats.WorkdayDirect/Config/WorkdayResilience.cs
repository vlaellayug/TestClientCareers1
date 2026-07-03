namespace Ph.Ats.WorkdayDirect.Config
{
    /// <summary>
    /// Configures retry and throttling behavior for outbound Workday requests.
    /// </summary>
    public sealed class WorkdayResilience
    {
        /// <summary>
        /// Gets or sets the maximum number of concurrent outbound Workday requests allowed per application instance.
        /// </summary>
        public int MaxConcurrentRequests { get; set; } = 6;

        /// <summary>
        /// Gets or sets how many retry attempts should be made for transient or rate-limited requests.
        /// </summary>
        public int RetryCount { get; set; } = 4;

        /// <summary>
        /// Gets or sets the base retry delay in milliseconds used when Workday does not return a Retry-After header.
        /// </summary>
        public int BaseRetryDelayMs { get; set; } = 500;

        /// <summary>
        /// Gets or sets the maximum retry delay in milliseconds when exponential backoff is used.
        /// </summary>
        public int MaxRetryDelayMs { get; set; } = 10000;
    }
}
