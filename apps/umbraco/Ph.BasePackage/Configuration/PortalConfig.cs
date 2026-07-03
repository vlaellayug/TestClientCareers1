namespace Ph.BasePackage.Configuration
{
    public sealed class PortalConfig
    {
        public const string ConfigSectionName = "Portal";

        /// <summary>
        /// Gets the portal secret key
        /// </summary>
        public required string Secret { get; set; }
    }
}