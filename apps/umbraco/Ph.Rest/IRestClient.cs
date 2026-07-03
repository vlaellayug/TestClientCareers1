using Microsoft.Extensions.Primitives;

namespace Ph.Rest
{
    /// <summary>
    /// REST Client implementation
    /// </summary>
    public interface IRestClient
    {
        /// <summary>
        /// Gets the configuration
        /// </summary>
        /// <returns>The current configuration</returns>
        IRestConfig GetConfig();

        /// <summary>
        /// Gets the underlying client being used
        /// </summary>
        HttpClient Client { get; }
    }
}