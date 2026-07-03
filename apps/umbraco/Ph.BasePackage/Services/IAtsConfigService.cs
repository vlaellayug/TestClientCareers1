namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Interface for exposing ATS information in a common way
    /// </summary>
    public interface IAtsConfigService
    {
        /// <summary>
        /// Gets the endpoint of the ATS being connected to
        /// </summary>
        public string EndpointUrl { get; }

        /// <summary>
        /// Gets the username / api key being used
        /// </summary>
        public string Username { get; }

        /// <summary>
        /// Gets all the configuration as a raw JSON value
        /// </summary>
        /// <returns>JSON</returns>
        public string GetConfigJson();
    }
}
