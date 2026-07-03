namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Represents the configuration settings specifically for the application submission process.
    /// This class is designed to bind a section from the application's configuration source (e.g., appsettings.json)
    /// to strongly-typed properties, providing a clear and maintainable way to manage application-related settings.
    /// </summary>
    public sealed class ApplyConfig
    {
        /// <summary>
        /// Defines the name of the configuration section within the application's settings (e.g., appsettings.json)
        /// that corresponds to the <see cref="ApplyConfig"/> class.
        /// </summary>
        public const string ConfigSectionName = "Apply";

        /// <summary>
        /// Gets or sets a value indicating whether a verification token (e.g., CAPTCHA, anti-forgery token)
        /// is required for application submissions.
        /// </summary>
        /// <remarks>
        /// When <see langword="true"/>, the application submission process will enforce the presence and validation
        /// of a verification token. This is primarily used as a security measure to mitigate automated spam submissions
        /// and ensure that applications originate from legitimate users rather than bots, thereby improving data quality
        /// and reducing processing overhead for invalid submissions.
        /// </remarks>
        public bool RequireVerificationToken { get; set; }

        /// <summary>
        /// Gets the schema version
        /// </summary>
        public string SchemaVersion { get; set; } = "1.0.0";

        /// <summary>
        /// Gets the job application form type
        /// </summary>
        public string ApplyFormType { get; set; } = "jobApplication";
    }
}