namespace Ph.ConfigProviders.Models
{
    /// <summary>
    /// Used to hold and return the configuration settings list
    /// </summary>
    public sealed class ConfigSettings
    {
        /// <summary>
        /// The list of settings
        /// </summary>
        public List<DatabaseSettingList> Settings { get; internal set; } = new();
    }
}
