using System.Net.Http.Headers;

namespace Ph.Rest
{
    /// <summary>
    /// Represents a service for returning any authorisation / access token that is added to request headers
    /// </summary>
    public interface ITokenService
    {
        /// <summary>
        /// Call to get a token
        /// </summary>
        /// <param name="client">The current HTTP Client instance</param>
        /// <param name="cancellationToken">A cancellation token</param>
        /// <returns>A token</returns>
        Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds the given token to the passed HTTP headers
        /// </summary>
        /// <param name="headers">The HTTP header collection</param>
        /// <param name="token">The token to add</param>
        void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token);
    }
}