using Microsoft.Extensions.Configuration;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extends the configuration bindings
    /// </summary>
    public static class ConfigurationExtensions
    {
        public const string PhSectionKey = "PhCreative:";

        /// <summary>
        /// Gets a configuration section within the 'PhCreative' section of appSettings
        /// </summary>
        /// <param name="config">The config</param>
        /// <param name="key">The name of the section to find within the PhCreative: section</param>
        /// <returns>The configuration options</returns>
        public static IConfigurationSection GetPhSection(this IConfiguration config, string key) => config.GetSection(PhSectionKey + key);

        /// <summary>
        /// Binds the configuration to a section within the 'PhCreative' section of appSettings
        /// </summary>
        /// <param name="config">The config</param>
        /// <param name="key">The name of the section to find within the PhCreative: section</param>
        /// <param name="instance">The instance to bind</param>
        public static void BindPhSection(this IConfiguration config, string key, object instance) => config.Bind(PhSectionKey + key, instance);
    }
}
