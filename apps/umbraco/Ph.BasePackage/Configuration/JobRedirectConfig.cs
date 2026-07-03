namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Configuration for job redirect service
    /// </summary>
    public sealed class JobRedirectConfig
    {
        public const string ConfigSectionName = "JobRedirect";

        /// <summary>
        /// Get whether this feature is enabled
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Gets the name of the query string parameter(s) containing the job reference. You can have multiple.
        /// </summary>
        public required string[] ReferenceKeys { get; set; } = ["jobrec"];

        /// <summary>
        /// Gets the name of the query string parameter containing the optional culture name
        /// </summary>
        public string CultureKey { get; set; } = "culture";

        /// <summary>
        /// Gets the name of the field for the Azure Job that contains the reference. By default this is the "Id" field.
        /// </summary>
        public required string ReferenceField { get; set; } = "Id";
    }
}