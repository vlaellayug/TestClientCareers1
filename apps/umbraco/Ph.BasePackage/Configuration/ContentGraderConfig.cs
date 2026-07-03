using System.ComponentModel.DataAnnotations;

namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Content Grader configuration
    /// </summary>
    /// <remarks>These are defaults that will be overriden by anything in appSettings.json</remarks>
    public sealed class ContentGraderConfig
    {
        public const string ConfigSectionName = "ContentGrader";

        /// <summary>
        /// Get the grader URL
        /// </summary>
        [Url]
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Get the token / API key
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public string Token { get; set; } = string.Empty;
    }
}
