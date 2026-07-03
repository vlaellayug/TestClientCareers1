namespace Ph.Rest
{
    /// <summary>
    /// Represents the basic configuration values needed for the REST client
    /// </summary>
    public interface IRestConfig
    {
        /// <summary>
        /// Gets the friendly name of the service (for logging)
        /// </summary>
        string ServiceName { get; }

        /// <summary>
        /// Gets the base API URL used for all requests
        /// </summary>
        Uri ApiBaseUri { get; }
    }
}
