namespace Ph.ConfigProviders.Models
{
    /// <summary>
    /// Request model for importing appsettings-style JSON.
    /// </summary>
    public sealed class BulkImportRequest
    {
        /// <summary>
        /// Gets or sets the raw JSON payload.
        /// </summary>
        public string Json { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the target environment name.
        /// </summary>
        public string? Environment { get; set; }

        /// <summary>
        /// Gets or sets the current user id.
        /// </summary>
        public int UserId { get; set; } = -1;

        /// <summary>
        /// Gets or sets whether created keys can be deleted.
        /// </summary>
        public bool Deletable { get; set; } = true;

        /// <summary>
        /// Gets or sets whether to auto-wrap the supplied JSON in a top-level "PhCreative" object when the root does
        /// not already contain a "PhCreative" property. Defaults to true since most keys live under that section.
        /// </summary>
        public bool WrapInPhCreative { get; set; } = true;
    }
}
