namespace Ph.Recognitions
{
    public sealed class RecognitionsConfig
    {
        /// <summary>
        /// Get the SQL table name used to store recognitions
        /// </summary>
        internal const string RecognitionsTableName = "Recognitions";

        /// <summary>
        /// Gets the section alias
        /// </summary>
        internal const string SectionAlias = "phRecognitions";

        /// <summary>
        /// Gets the section name
        /// </summary>
        internal const string SectionName = "Recognitions";

        /// <summary>
        /// The MVC plugin area name for controllers
        /// </summary>
        internal const string PluginAreaName = "PhRecognitions";

        /// <summary>
        /// The tree alias
        /// </summary>
        internal const string TreeAlias = "recognitionsTree";

        /// <summary>
        /// The CORS policy name that will be used on the public endpoints
        /// </summary>
        internal const string CorsPolicyName = "RecognitionsCorsPolicy";

        public const string ConfigSectionName = "Recognitions";

        /// <summary>
        /// The domains allowed to access the public API endpoints
        /// </summary>
        public string[] CorsAllowedDomains { get; set; } = [];

        /// <summary>
        /// The API Key used to access the GET endpoint that fetches all the visible and approved recognitions
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;        
    }
}
