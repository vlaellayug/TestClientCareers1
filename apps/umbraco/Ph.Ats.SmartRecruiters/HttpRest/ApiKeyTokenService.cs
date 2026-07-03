using Microsoft.Extensions.Options;
using Ph.Rest;
using System.Net.Http.Headers;

namespace Ph.Ats.SmartRecruiters.HttpRest
{
    /// <summary>
    /// Used to add authorisation header to SmartRecruiter REST requests using an API key (X-SmartToken)
    /// </summary>
    /// <remarks>
    /// See https://developers.smartrecruiters.com/docs/api-key
    /// </remarks>
    public sealed class ApiKeyTokenService : ITokenService
    {
        private readonly IOptions<SmartConfig> config;

        public ApiKeyTokenService(IOptions<SmartConfig> config)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
        }

        /// <summary>
        /// Adds the API key to the headers
        /// </summary>
        /// <param name="headers">The HTTP headers</param>
        /// <param name="token">The API key token</param>
        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            headers.Add("X-SmartToken", token.Token);
        }

        /// <summary>
        /// Gets the API key for SmartRecruiters
        /// </summary>
        /// <param name="client">The current HTTP client</param>
        /// <returns>An API key</returns>
        /// <remarks>
        /// This needs testing as is only theoretical as not got an API key to use
        /// </remarks>
        public Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            return Task.FromResult((IAccessToken)new ApiKeyToken()
            {
                Token = config.Value.ClientId
            });
        }

    }
}
