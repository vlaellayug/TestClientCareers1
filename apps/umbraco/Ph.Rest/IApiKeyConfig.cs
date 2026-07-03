namespace Ph.Rest
{
    /// <summary>
    /// Config that extends the rest config to one that includes an optional API key
    /// </summary>
    public interface IApiKeyConfig : IRestConfig
    {
        /// <summary>
        /// Gets the optional API key required for authenticated operations
        /// </summary>
        public string? ApiKey { get; set; }
    }
}