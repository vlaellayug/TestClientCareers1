namespace Ph.ConfigProviders.Models
{
    public sealed class DatabaseSetting
    {
        public DatabaseSetting()
        {
        }

        /// <summary>
        /// Insantiates a new setting with the key and value
        /// </summary>
        /// <param name="id">The key</param>
        /// <param name="value">The value</param>
        public DatabaseSetting(string id, string? value)
        {
            Id = id;
            Value = value;
        }

        /// <summary>
        /// The key
        /// </summary>
        public string Id { get; private set; } = string.Empty;

        /// <summary>
        /// The value
        /// </summary>
        public string? Value { get; private set; }
    }
}
