using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.CultureHq.Services;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.CultureHq.BackOffice
{
    /// <summary>
    /// Back-office proxy that lets the CultureHq Stories picker search and page through
    /// approved stories without the partner token ever reaching the browser.
    /// </summary>
    /// <remarks>
    /// Requires back-office authentication (<see cref="UmbracoAuthorizedApiController"/>).
    /// The organisation is taken from per-site configuration inside the client, never from
    /// the request. URL: <c>/umbraco/backoffice/Ph/CultureHqStories/Search</c>.
    /// <para>
    /// This endpoint always responds with HTTP 200 and a structured envelope
    /// (<c>{ ok, code, message, stories, pagination }</c>). Downstream failures — including a
    /// CultureHQ 401 from a bad partner token — must NOT be propagated as HTTP 401/403,
    /// because Umbraco's back-office HTTP interceptor treats those as an expired CMS session
    /// and forces the login screen. Authentication of the request itself is already handled
    /// by <see cref="UmbracoAuthorizedApiController"/>, so any error here is a downstream
    /// problem the editor should see as an inline message, logged server-side.
    /// </para>
    /// </remarks>
    [PluginController("Ph")]
    public sealed class CultureHqStoriesController : UmbracoAuthorizedApiController
    {
        private readonly ICultureHqStoriesClient client;
        private readonly ILogger<CultureHqStoriesController> logger;

        public CultureHqStoriesController(
            ICultureHqStoriesClient client,
            ILogger<CultureHqStoriesController> logger)
        {
            this.client = client ?? throw new ArgumentNullException(nameof(client));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Searches approved stories. An empty <paramref name="query"/> returns the latest
        /// approved stories. Always returns HTTP 200 with a structured envelope.
        /// </summary>
        public async Task<IActionResult> Search(
            string? query = null,
            int limit = 20,
            string? cursor = null,
            CancellationToken ct = default)
        {
            var result = await client.GetApprovedStoriesAsync(query, limit, cursor, ct);

            if (result.Success)
            {
                return new JsonResult(new
                {
                    ok = true,
                    stories = result.Stories,
                    pagination = new
                    {
                        limit = result.Pagination?.Limit ?? limit,
                        nextCursor = result.Pagination?.NextCursor,
                        hasMore = result.Pagination?.HasMore ?? false,
                    },
                });
            }

            var code = MapCode(result.Outcome);
            var message = FriendlyMessage(result.Outcome, result.Message);

            // The client already logs the technical detail at Warning. Log here too so the
            // failure is tied to the back-office request, then hand the editor a 200 with a
            // friendly message rather than an auth-shaped status code.
            logger.LogWarning("CultureHq employee story search failed for the back office: {Outcome} ({Code}). {Detail}", result.Outcome, code, result.Message ?? "(no detail)");

            return new JsonResult(new { ok = false, code, message });
        }

        private static string MapCode(CultureHqOutcome outcome) => outcome switch
        {
            CultureHqOutcome.InvalidOrganization => "invalid_organization",
            CultureHqOutcome.InvalidQuery => "invalid_query",
            CultureHqOutcome.Unauthorized => "unauthorized",
            CultureHqOutcome.RateLimited => "rate_limited",
            CultureHqOutcome.ServerError => "server_error",
            _ => "transport_error",
        };

        // Editor-facing copy. Deliberately avoids leaking token/config detail; the technical
        // detail stays in the server log.
        private static string FriendlyMessage(CultureHqOutcome outcome, string? detail) => outcome switch
        {
            CultureHqOutcome.InvalidOrganization =>
                "This site's API organisation isn't authorised. Please contact an administrator.",
            CultureHqOutcome.InvalidQuery =>
                "That search couldn't be processed. Try a different search term.",
            CultureHqOutcome.Unauthorized =>
                "API rejected the connection. The API token may be missing or invalid — please contact an administrator.",
            CultureHqOutcome.RateLimited =>
                "API is rate limiting requests right now. Please wait a moment and try again.",
            CultureHqOutcome.ServerError =>
                "API returned an error. Please try again shortly.",
            _ =>
                "Couldn't reach API. Please check your connection and try again.",
        };
    }
}
