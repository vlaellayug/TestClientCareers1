using System.ComponentModel.DataAnnotations;

namespace Ph.BasePackage.Configuration
{
    public sealed class DashboardConfig
    {
        public const string ConfigSectionName = "Dashboard";

        /// <summary>
        /// Gets the URL of the API that powers the welcome dashboard
        /// </summary>
        [Url]
        public required string WelcomeApiUrl { get; set; }

        /// <summary>
        /// Gets the API key required for requests
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public required string ApiKey { get; set; }
    }
}
