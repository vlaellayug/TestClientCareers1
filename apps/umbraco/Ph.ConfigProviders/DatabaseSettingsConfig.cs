namespace Ph.ConfigProviders
{
    /// <summary>
    /// Configuration for the Database Settings provider
    /// </summary>
    public sealed class DatabaseSettingsConfig
    {
        // <summary>
        /// Get the SQL table name used to store settings
        /// </summary>
        internal const string SettingsTableName = "hdAppSettings";

        internal const string ValueTypeText = "Text";

        internal const string ValueTypeFile = "File";

        /// <summary>
        /// Indicates "All" environments
        /// </summary>
        internal const string EnvAllValue = "A";

        /// <summary>
        /// Gets the encryption key name used to encrypt/decrypt settings
        /// </summary>
        public const string EncryptionKeyName = "HappyDance_ConfigKey";
    }
}
