using System.ComponentModel.DataAnnotations;

namespace Ph.JobAlerts
{
    /// <summary>
    /// Represents the configuration for Job Alerts. These are defaults that will be overridden by anything in appSettings.json under PhCreative:JobAlerts
    /// </summary>
    public sealed class JobAlertConfig
    {
        public const string ConfigSectionName = "JobAlerts";

        /// <summary>
        /// Get the SQL table name used to store alerts
        /// </summary>
        internal const string JobAlertTableName = "JobAlert";

        /// <summary>
        /// Get the SQL table name used to store stats of each run
        /// </summary>
        internal const string JobAlertRunTableName = "JobAlertRun";

        /// <summary>
        /// Get the SQL table name used as the durable queue for pending alert sends
        /// </summary>
        internal const string JobAlertPendingSendTableName = "JobAlertPendingSend";

        /// <summary>
        /// The default number of days back in time to consider whether a job is new. The default of 1 means any jobs added in the last day are eligible for alerts.
        /// This should be coordinated with the scheduler (so if 1 day then scheduler runs once a day etc)
        /// </summary>
        [Range(1, 365)]
        public int DaysBack { get; set; } = 1;

        /// <summary>
        /// When a subscription email fails this many times consecutively the account is de-activated
        /// </summary>
        [Range(1, 50)]
        public int MaxFailuresBeforeDisabling { get; set; } = 7;

        /// <summary>
        /// The maximum jobs to show in a single email
        /// </summary>
        [Range(10, 100)]
        public int MaxNewJobsToFetch { get; set; } = 50;

        /// <summary>
        /// The maximum number of invites to send in any given <see cref="InvitePeriod"/> (for the same email address)
        /// This includes gmail addresses before th (+) symbol as this is used to create unique
        /// addresses
        /// </summary>
        [Range(1, 50)]
        public int MaxInvitesToSend { get; set; } = 10;

        /// <summary>
        /// Gets the time period in which we check for the <see cref="MaxInvitesToSend"/>
        /// </summary>
        public TimeSpan InvitePeriod { get; set; } = TimeSpan.FromDays(1);

        /// <summary>
        /// Gets the number of days after which inactive subscriptions should be deleted
        /// </summary>
        [Range(1, 28)]
        public int DeleteInactiveAfterDays { get; set; } = 2;

        /// <summary>
        /// Whether to include the culture in the job search. For most sites it's not needed.
        /// </summary>
        public bool IncludeCulture { get; set; } = false;

        /// <summary>
        /// Gets the key passed to the job alert sending controller
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public string? SendRunKey { get; set; }

        /// <summary>
        /// Get the time period that we pause between creating email alerts (to avoid throttling index)
        /// </summary>
        public TimeSpan CreationDelayPeriod { get; set; } = TimeSpan.FromMilliseconds(500);

        /// <summary>
        /// Gets the number of months after which a subscription is considered expired and should be deleted (unless renewed)
        /// </summary>
        [Range(3, 36)]
        public int ExpiryMonths { get; set; } = 12;

        /// <summary>
        /// How often the internal recurring scheduler fires the alert cycle. Set to <see cref="TimeSpan.Zero"/> or disable via <see cref="SchedulerEnabled"/> to rely solely on the external HTTP trigger.
        /// </summary>
        public TimeSpan PollingInterval { get; set; } = TimeSpan.FromHours(1);

        /// <summary>
        /// When true the internal recurring scheduler will run; when false the cycle only runs when the HTTP endpoint is invoked.
        /// </summary>
        public bool SchedulerEnabled { get; set; } = true;

        /// <summary>
        /// Controls what the internal recurring scheduler does when it ticks. Use <c>FullCycle</c> to generate new
        /// alerts and drain the queue, or <c>MaintenanceOnly</c> to only recover/drain/purge existing queue work.
        /// Manual and external HTTP triggers always run the full cycle.
        /// </summary>
        public string SchedulerMode { get; set; } = JobAlertSchedulerModes.FullCycle;

        /// <summary>
        /// Optional JobAlerts-specific base URL override. When unset, the resolver falls back to
        /// <c>Umbraco:CMS:WebRouting:UmbracoApplicationUrl</c>, then to the first Umbraco domain assigned to the
        /// home page, then to the home page's absolute URL. Set this only when you specifically want JobAlerts
        /// emails to point at a different host from the rest of the site (e.g. on staging).
        /// </summary>
        public string? SiteBaseUrl { get; set; }

        /// <summary>
        /// Maximum number of pending alerts processed in parallel during the drain phase.
        /// </summary>
        [Range(1, 32)]
        public int MaxDegreeOfParallelism { get; set; } = 4;

        /// <summary>
        /// Maximum number of send attempts per pending alert before it is moved to <c>Dead</c>.
        /// </summary>
        [Range(1, 20)]
        public int MaxAttempts { get; set; } = 5;

        /// <summary>
        /// Base interval for exponential backoff on transient send failures. Effective delay is <c>BaseBackoff * 2^(AttemptCount-1) + jitter</c>.
        /// </summary>
        public TimeSpan BaseBackoff { get; set; } = TimeSpan.FromMinutes(2);

        /// <summary>
        /// How long an alert may remain <c>InFlight</c> before it is treated as abandoned and returned to the retry queue.
        /// This guards against process crashes or worker failures after a row has been claimed but before its outcome is recorded.
        /// </summary>
        public TimeSpan InFlightTimeout { get; set; } = TimeSpan.FromMinutes(30);

        /// <summary>
        /// Number of days to retain <c>Dead</c> pending-send rows for operator triage before purging them.
        /// </summary>
        [Range(1, 365)]
        public int DeadRetentionDays { get; set; } = 30;

        /// <summary>
        /// Number of days to retain successfully <c>Sent</c> pending-send rows for diagnostics before purging them.
        /// </summary>
        [Range(1, 90)]
        public int SentRetentionDays { get; set; } = 7;

        /// <summary>
        /// How long to wait when trying to acquire the cross-instance application lock before giving up and skipping the run.
        /// </summary>
        [Range(0, 600)]
        public int LockTimeoutSeconds { get; set; } = 5;

        /// <summary>
        /// Maximum number of pending alert rows claimed per drain iteration.
        /// </summary>
        [Range(1, 10000)]
        public int BatchSize { get; set; } = 100;

        /// <summary>
        /// When non-empty, only subscribers whose email matches one of these patterns will receive alerts.
        /// Used in staging environments to test against real SMTP/Umbraco/Azure Search without spamming the live
        /// subscriber base. Patterns support a leading <c>*</c> wildcard (e.g. <c>*@happydance.love</c>) for
        /// domain matching, or are compared case-insensitively as full addresses otherwise.
        /// Leave empty/null in production — the guard is a no-op when the array is null or empty.
        /// </summary>
        public string[]? RecipientAllowlist { get; set; }
    }
}
