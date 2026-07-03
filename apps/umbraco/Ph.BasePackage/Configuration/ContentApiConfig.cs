namespace Ph.BasePackage.Configuration
{
    public class ContentApiConfig
    {
        public const string ApiName = "hd";

        public const string ConfigSectionName = "ContentApi";

        /// <summary>
        ///  Gets or sets the API key used for authorizing API access
        /// </summary>
        public string? ApiKey { get; set; }
    }
}
