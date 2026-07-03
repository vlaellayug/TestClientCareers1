namespace Ph.EasyApply.Api.Logging.Models
{
    /// <summary>
    /// Represents the options for application log maintenance, including scheduling and retention settings.
    /// </summary>
    public sealed class ApplicationLogMaintenanceOptions
    {
        /// <summary>
        /// Get the configuration section name for application log maintenance options.
        /// </summary>
        public const string ConfigSectionName = "AtsApply:ApplicationLogMaintenance";

        /// <summary>
        /// Cron expression for first run time. Leave blank to use DefaultDelay.
        /// Standard 5-field format: "15 2 * * *" => 02:15 daily.
        /// </summary>
        public string? FirstRunTimeCron { get; set; } = "15 2 * * *";

        /// <summary>
        /// How often to run. Daily is recommended.
        /// </summary>
        public TimeSpan Period { get; set; } = TimeSpan.FromDays(1);

        /// <summary>
        /// Raw log retention window. Suggest 45-60 days.
        /// </summary>
        public int RetentionDays { get; set; } = 45;
    }
}