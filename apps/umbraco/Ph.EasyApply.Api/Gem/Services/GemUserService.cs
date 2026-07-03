using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.EasyApply.Api.Gem.HttpRest;
using Ph.EasyApply.Api.Gem.Models;
using Ph.Rest;

namespace Ph.EasyApply.Api.Gem.Services
{
    /// <summary>
    /// Service for retieving users from GEM
    /// When creating candidates, we need to know the user ID of the person creating the candidate.
    /// </summary>
    public sealed class GemUserService
    {
        private readonly GemRestClient gemRestClient;
        private readonly ILogger<GemCandidateService> logger;
        private readonly IOptions<GemConfig> config;
        private static string? _cachedUserId;

        public GemUserService(GemRestClient gemRestClient, ILogger<GemCandidateService> logger, IOptions<GemConfig> config)
        {
            this.gemRestClient = gemRestClient;
            this.logger = logger;
            this.config = config;
        }

        /// <summary>
        /// Gets a Gem user by email address (users are not candidates; they are people who can log in to the Gem system)
        /// Note this returns an array even though we only expect one user to be returned.
        /// </summary>
        /// <param name="email">The email address of the user</param>
        /// <param name="ct">The optional cancellation token</param>
        /// <returns>A response</returns>
        public async Task<ResponseWrapper<IEnumerable<GemUser>, GemErrorModel>> GetUserByEmailAsync(string email, CancellationToken ct = default)
        {
            Dictionary<string, StringValues> queryParams = new()
            {
                { "email", email }
            };

            var response = await gemRestClient.Get<IEnumerable<GemUser>, GemErrorModel>("/users", queryParams, cancellationToken: ct);

            if (response.Success)
            {
                logger.LogDebug("Retrieved GEM user {user} for email {email}", response.Model, email);
            }
            else
            {
                logger.LogError("Failed to retrieve GEM user for email {email} - {error}", email, response.ErrorModel);
            }

            return response;
        }

        /// <summary>
        /// Gets the user ID for the API. This is used to create candidates in GEM.
        /// This is cached for the lifetime of the application.
        /// </summary>
        /// <param name="ct">Optional cancellation token</param>
        /// <returns>A string or null if not found</returns>
        public async Task<string?> GetUserIdForApi(CancellationToken ct = default)
        {
            if (_cachedUserId != null)
            {
                return _cachedUserId;
            }

            if (!config.Value.IsConfigured())
            {
                logger.LogWarning("Gem API: Configuration is not valid. Please check the API key, secret, and user ID/email has been set.");
                return null;
            }

            if (!string.IsNullOrEmpty(config.Value.ApiUserId))
            {
                _cachedUserId = config.Value.ApiUserId.Trim();
                return _cachedUserId;
            }

            if (!string.IsNullOrEmpty(config.Value.ApiUserEmail))
            {
                var response = await GetUserByEmailAsync(config.Value.ApiUserEmail.Trim(), ct);

                if (response.Success)
                {
                    _cachedUserId = response.Model.First().Id;
                    return _cachedUserId;
                }
                else
                {
                    logger.LogWarning("Gem API: Failed to retrieve user ID for email {email}. Please check the email is a valid Gem email.", config.Value.ApiUserEmail);
                }
            }

            return null;
        }
    }
}
