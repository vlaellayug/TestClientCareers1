using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ph.Modules.Services
{
    /// <summary>
    /// Represents a service that can redirect from a query string to a job detail page
    /// </summary>
    public interface IJobRefRedirectService
    {
        /// <summary>
        /// If you pass in a job id (reference) and optional culture it returns the job URL from the careers site
        /// </summary>
        /// <param name="id">The job id</param>
        /// <param name="culture">The optional culture</param>
        /// <param name="field">The name of the job field. Defaults to the Id field (primary key)</param>
        /// <returns>The job URL or null if not found</returns>
        Task<string?> GetUrlForJobReference(string id, string? culture = null, string field = "Id", CancellationToken cancellationToken = default);

        /// <summary>
        /// Attempts to parse a job reference from query string and then looks up job with that identifier and returns a redirect to it (if found)
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <returns>A redirect to a job or null if no job found</returns>
        /// <remarks>This must be enabled in the config for it to work</remarks>
        Task<IActionResult?> GetRedirectForJobReference(HttpRequest request, CancellationToken cancellationToken = default);
    }
}