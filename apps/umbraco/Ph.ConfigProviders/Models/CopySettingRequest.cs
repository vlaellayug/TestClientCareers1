namespace Ph.ConfigProviders.Models
{
    /// <summary>
    /// Request to copy a single setting from one environment row to another. Both text and file settings are
    /// supported. The target environment must not already contain a row with the same key.
    /// </summary>
    public sealed class CopySettingRequest
    {
        /// <summary>
        /// Gets or sets the key to copy.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the source environment code (A, P, S, D).
        /// </summary>
        public char SourceEnv { get; set; }

        /// <summary>
        /// Gets or sets the target environment code (A, P, S, D).
        /// </summary>
        public char TargetEnv { get; set; }

        /// <summary>
        /// Gets or sets the user performing the copy.
        /// </summary>
        public int UserId { get; set; } = -1;
    }
}
