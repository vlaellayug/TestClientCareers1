using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;

namespace Ph.Modules.Services
{
    /// <summary>
    /// Base Service for getting the URL of a job based on it's reference (identifier) from a querystring and then redirecting to the associated job detail page
    /// There will be concrete implementations of these for Azure search and GTS
    /// </summary>
    public abstract class JobRefRedirectServiceBase : IJobRefRedirectService
    {
        protected readonly JobRedirectConfig config;

        protected JobRefRedirectServiceBase(IOptions<JobRedirectConfig> config)
        {
            this.config = config?.Value ?? throw new ArgumentNullException(nameof(config));
        }

        /// <summary>
        /// If you pass in a job id (reference) and optional culture it returns the job URL from the careers site
        /// </summary>
        /// <param name="id">The job id</param>
        /// <param name="culture">The optional culture</param>
        /// <param name="field">The name of the job field in the Azure index that contains the Id being searched for. Defaults to the Id field (primary key)</param>
        /// <returns>The job URL or null if not found</returns>
        public abstract Task<string?> GetUrlForJobReference(string id, string? culture = null, string field = "Id", CancellationToken cancellationToken = default);

        /// <summary>
        /// Attempts to parse a job reference from query string and then looks up job with that identifier and returns a redirect to it (if found)
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <returns>A redirect to a job or null if no job found</returns>
        /// <remarks>This must be enabled in the config for it to work</remarks>
        public virtual async Task<IActionResult?> GetRedirectForJobReference(HttpRequest request, CancellationToken cancellationToken = default)
        {
            // Fast exit
            if (!config.Enabled || !request.QueryString.HasValue)
            {
                return null;
            }

            // Iterate keys (FIFO priority)
            foreach (var key in config.ReferenceKeys)
            {
                if (request.Query.TryGetValue(key, out var identifier) && !string.IsNullOrWhiteSpace(identifier))
                {
                    // Try to get culture from query, otherwise null
                    request.Query.TryGetValue(config.CultureKey, out var culture);

                    string? url = await GetUrlForJobReference(identifier.ToString().ToLowerInvariant(), culture, config.ReferenceField, cancellationToken);

                    if (url != null)
                    {
                        // Preserve the original query string in the redirect
                        return new RedirectResult(url + request.QueryString.Value);
                    }
                }
            }

            return null;
        }
    }
}