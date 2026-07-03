namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Open AI related features config
    /// </summary>
    /// <remarks>These are defaults that will be overriden by anything in appSettings.json</remarks>
    public sealed class OpenAIFeatures
    {
        /// <summary>
        /// Gets whether to add the blog suggestions content app to blog categories
        /// </summary>
        public bool BlogSuggester { get; set; }

        /// <summary>
        /// Gets whether the Content Adviser runs
        /// </summary>
        public bool Adviser { get; set; } = true;

        /// <summary>
        /// Gets whether the Seo Adviser runs
        /// </summary>
        public bool SeoAdviser { get; set; } = true;

        /// <summary>
        /// Gets whether the Content Adviser will generate suggestions
        /// </summary>
        public bool AdviserSuggestions { get; set; }

        /// <summary>
        /// Gets whether application logs are analysed for errors and potential solutions by OpenAI, and if the suggestions are logged in the database and shown in the application log details view
        /// </summary>
        public bool ApplicationAnalyser { get; set; } = true;

        /// <summary>
        /// Gets whether to log token usage
        /// </summary>
        public bool LogTokenUsage { get; set; } = true;
    }
}
