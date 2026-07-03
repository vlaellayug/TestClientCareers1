namespace Ph.JobAlerts.Models
{
    /// <summary>
    /// Read-only snapshot of the JobAlerts runtime configuration, surfaced on the back-office dashboard so
    /// operators can verify the recurring scheduler is set up correctly without trawling logs or appsettings.
    /// </summary>
    /// <remarks>
    /// Deliberately omits secret values (<c>SendRunKey</c>) and PII-adjacent values (the contents of
    /// <c>RecipientAllowlist</c>). The allowlist is reported as a boolean flag plus pattern count — enough
    /// to know "staging mode is active" without exposing the test addresses to every back-office user.
    /// </remarks>
    public sealed class ConfigSnapshot
    {
        /// <summary>
        /// Whether the JobAlerts feature is enabled at the site level (<c>PhCreative:Features:JobAlerts</c>).
        /// When <c>false</c> the recurring scheduler exits immediately each tick and the sign-up API returns 404 —
        /// see the project README for the full list of what the flag does and doesn't gate.
        /// </summary>
        public bool FeatureEnabled { get; set; }

        /// <summary>
        /// The ASP.NET Core environment name (e.g. <c>Production</c>, <c>Staging</c>, <c>Development</c>).
        /// Surfaced so operators can see at a glance which environment they're looking at — relevant for
        /// understanding why the recurring scheduler may have refused to start (the safety assertion only fires
        /// outside Production when no allowlist is set).
        /// </summary>
        public string EnvironmentName { get; set; } = string.Empty;

        /// <summary>The base URL the resolver came up with, or <c>null</c> if resolution failed.</summary>
        public string? ResolvedBaseUrl { get; set; }

        /// <summary>
        /// Which source the resolved URL came from. One of: <c>JobAlertsSiteBaseUrl</c>,
        /// <c>UmbracoApplicationUrl</c>, <c>UmbracoDomain</c>, <c>HomePageUrl</c>, or <c>None</c>.
        /// </summary>
        public string? ResolvedBaseUrlSource { get; set; }

        /// <summary>Whether the internal recurring scheduler is enabled.</summary>
        public bool SchedulerEnabled { get; set; }

        /// <summary>How often the recurring scheduler ticks (ISO 8601 duration / hh:mm:ss).</summary>
        public string PollingInterval { get; set; } = string.Empty;

        /// <summary>What the internal scheduler does on each tick: <c>FullCycle</c> or <c>MaintenanceOnly</c>.</summary>
        public string SchedulerMode { get; set; } = string.Empty;

        /// <summary>Lookback window for "new" jobs in days.</summary>
        public int DaysBack { get; set; }

        /// <summary>Maximum send attempts per pending alert before moving to Dead.</summary>
        public int MaxAttempts { get; set; }

        /// <summary>Base backoff for retries (effective delay is <c>BaseBackoff × 2^(attempt-1) + jitter</c>).</summary>
        public string BaseBackoff { get; set; } = string.Empty;

        /// <summary>How long a claimed row may remain InFlight before the cycle returns it to Pending.</summary>
        public string InFlightTimeout { get; set; } = string.Empty;

        /// <summary>Days to retain successfully Sent queue rows before purging them.</summary>
        public int SentRetentionDays { get; set; }

        /// <summary>Days to retain Dead queue rows for operator triage before purging them.</summary>
        public int DeadRetentionDays { get; set; }

        /// <summary>Concurrent SMTP sends in the drain phase.</summary>
        public int MaxDegreeOfParallelism { get; set; }

        /// <summary>Rows claimed per drain iteration.</summary>
        public int BatchSize { get; set; }

        /// <summary>Number of consecutive failures after which a subscription is deactivated.</summary>
        public int MaxFailuresBeforeDisabling { get; set; }

        /// <summary>
        /// <c>true</c> when <c>RecipientAllowlist</c> is configured with at least one non-empty pattern.
        /// In production this should always be <c>false</c>; on staging this is the visible signal that
        /// the cycle is running in "skip everyone not on the list" mode.
        /// </summary>
        public bool RecipientAllowlistActive { get; set; }

        /// <summary>Number of patterns configured in <c>RecipientAllowlist</c> (zero when inactive).</summary>
        public int RecipientAllowlistPatternCount { get; set; }

        /// <summary>Configured Umbraco SMTP host. Surfaced so development smoke tests can fail closed unless SMTP is local.</summary>
        public string? SmtpHost { get; set; }

        /// <summary><c>true</c> when SMTP is configured to a localhost host name or loopback address.</summary>
        public bool SmtpIsLocalhost { get; set; }
    }
}
