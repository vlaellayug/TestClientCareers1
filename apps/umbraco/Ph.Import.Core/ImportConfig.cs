using Ph.BasePackage.Configuration;
using Ph.Import.Core.Composing;

namespace Ph.Import.Core
{
    /// <summary>
    /// Default Configuration values that can be inherited from (thought it cannot be abstract as we do create instances)
    /// </summary>
    /// <remarks>
    /// Override the defaults in the PhCreative:Import section of appSettings.json - don't change them here!
    /// </remarks>
    public sealed class ImportConfig
    {
        /// <summary>
        /// Gets the name of the configuration section
        /// </summary>
        public const string ConfigSectionName = "Import";

        /// <summary>
        /// Get the name of the table used to store the historical import log
        /// </summary>
        public const string ImportLogTableName = "hdImportLog";

        /// <summary>
        /// Gets the config name of the AtsProvider key
        /// </summary>
        public const string AtsProviderKey = "AtsProvider";

        /// <summary>
        /// Gets the config name of the IndexProvider key
        /// </summary>
        public const string IndexProviderKey = "IndexProvider";

        /// <summary>
        /// Gets the ATS provider used for the import
        /// </summary>
        public string AtsProvider {get; set; } = "None";

        /// <summary>
        /// Gets the index provider used for the import. Defaults to AzureSearch.
        /// </summary>
        public required IndexProviderType IndexProvider { get; set; } = IndexProviderType.AzureSearch;

        /// <summary>
        /// Get the friendly name of the data source that the data is imported from eg. ATS name
        /// </summary>
        public string DataSourceName { get; set; } = "Default Datasource Name";

        /// <summary>
        /// Gets the relative path to where the import log is written
        /// </summary>
        public required string LogFileDirectory { get; set; } = "Logs/";

        /// <summary>
        /// Gets the relative path to where the import log JSON is written
        /// </summary>
        public required string LogFileJsonName { get; set; } = "importLog.json";

        /// <summary>
        /// Gets the email address to send any import errors to
        /// </summary>
        public required string ErrorEmailAddress { get; set; } = $"bed@{MailConfig.DefaultDomain}";

        /// <summary>
        /// Gets the relative path to the lookups cache directory
        /// </summary>
        public required string LookUpDirectory { get; set; } = "Lookups/";

        /// <summary>
        /// Gets the relative path to the job cache directory
        /// </summary>
        public required string JobCacheDirectory { get; set; } = "JobCache/";

        /// <summary>
        /// Gets or sets the 1 based position of the ID in the URL string. Normally this is 3 for multilingual sites (with host) and 2 for none.
        /// Update this in PhCreative:Import section of appSettings.json (don't change here)
        /// </summary>
        public int IdUrlPosition { get; set; } = 3;

        /// <summary>
        /// Gets the import key that is unique to this site
        /// </summary>
        public required string RunKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets the type of content being imported
        /// </summary>
        public required string ImportContentType { get; set; } = "job";

        /// <summary>
        /// Gets the cache key prefix for the lookups cache
        /// </summary>
        public required string LookupCacheKeyPrefix { get; set;} = "Ph.LookUps.";

        /// <summary>
        /// Gets the minimum jobs the external vacancy service is expected to return
        /// </summary>
        public int MinExpectedJobs { get; set; } = 1;

        /// <summary>
        /// When set to true the service won't send an alert if there are zero jobs returned
        /// </summary>
        public bool AllowZeroJobs { get; set; } = false;

        /// <summary>
        /// How many days worth of logs to keep in the DB
        /// </summary>
        public int MaxLogRetentionDays { get; set; } = 30;

        /// <summary>
        /// When true checks the ATS jobs list for duplicates based on the identifier
        /// </summary>
        public bool CheckForDuplicateJobs { get; set; }

        /// <summary>
        /// Enables the fast import path for ATS providers that expose a source-side modified timestamp.
        /// </summary>
        /// <remarks>
        /// When <c>false</c>, imports always use the full detail-fetch path even if the configured ATS implements
        /// summary signals. Hash comparison still applies, so unchanged jobs are not rewritten. This is intended as
        /// an operational kill switch if a provider&apos;s summary signal needs to be disabled quickly.
        /// </remarks>
        public bool EnableFastImport { get; set; } = true;

        /// <summary>
        /// How often a full detail refresh must run for ATS providers that support the summary-skip optimization.
        /// </summary>
        /// <remarks>
        /// When the time since the last successful full-refresh exceeds this interval, the next import bypasses
        /// the summary-skip path and fetches detail for every job. Hash comparison still runs, so only jobs that
        /// actually changed are written to the index. Default is one day. Combined (logical OR) with
        /// <see cref="FullRefreshHourOfDay"/> — either condition triggers a refresh.
        /// </remarks>
        public TimeSpan FullRefreshInterval { get; set; } = TimeSpan.FromDays(1);

        /// <summary>
        /// Optional hour of day (0-23, server local time) at or after which a full refresh must run if one hasn&apos;t
        /// already happened today. Lets you pin the expensive full refresh to a quiet window like 02:00 local.
        /// </summary>
        /// <remarks>
        /// Set to <c>null</c> (the default) to use only the rolling <see cref="FullRefreshInterval"/> check. When set,
        /// the first import that runs at or after the configured hour each day triggers a full refresh; subsequent
        /// imports the same day fall back to summary-skip. If no import happens to fire during the window the rolling
        /// interval still catches up. Values outside 0-23 are ignored as if unset.
        /// </remarks>
        public int? FullRefreshHourOfDay { get; set; }

        /// <summary>
        /// Safety cap: abort the import when it would delete more than this percentage of the currently-indexed jobs.
        /// </summary>
        /// <remarks>
        /// Defends against scenarios where an ATS API returns a partial summary (silent pagination failure, transient
        /// outage, etc.) that would otherwise be interpreted as "all the missing jobs were deleted" and trigger a
        /// mass-delete from the index. Set to <c>null</c> to disable the check.
        /// <para>
        /// <see cref="MaxDeleteAbsoluteFloor"/> prevents this check from being too jumpy on tenants with very few jobs.
        /// Force update (<c>forceUpdate=true</c>) does NOT bypass the cap — force is about overriding hash compare,
        /// not about authorising mass deletes.
        /// </para>
        /// </remarks>
        public int? MaxDeletePercentageThreshold { get; set; } = 25;

        /// <summary>
        /// Skip <see cref="MaxDeletePercentageThreshold"/> entirely when the current index has fewer jobs than this
        /// number. A percentage threshold is too noisy on small tenants — deleting 3 of 10 jobs is a normal day, not
        /// a catastrophe.
        /// </summary>
        public int MaxDeleteAbsoluteFloor { get; set; } = 10;
    }
}
