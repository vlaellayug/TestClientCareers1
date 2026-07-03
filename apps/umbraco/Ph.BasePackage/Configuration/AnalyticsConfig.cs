using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// The analytics section configuration
    /// </summary>
    /// <remarks>These are defaults that will be overriden by anything in appSettings.json</remarks>
    public sealed class AnalyticsConfig
    {
        public const string ConfigSectionName = "Analytics";

        /// <summary>
        /// Gets the URL of an analytics report that is then embedded in backoffice within the SEO section
        /// </summary>
        [Url]

        public string? ReportUrl { get; set; }

        /// <summary>
        /// Gets whether a report has been set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(ReportUrl))]
        public bool HasReport => !string.IsNullOrWhiteSpace(this.ReportUrl) && this.ReportUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }
}
