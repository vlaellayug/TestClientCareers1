using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Services;

namespace Ph.Modules.Middleware
{
    /// <summary>
    /// Used to add CSP to header of backoffice responses, when configured
    /// </summary>
    /// <remarks>
    /// See https://developer.mozilla.org/en-US/docs/Web/HTTP/Headers/Content-Security-Policy
    /// This middleware specifically handles /umbraco paths with a separate CSP policy
    /// </remarks>
    public sealed class BackOfficeContentSecurityPolicyMiddleware
    {
        private readonly RequestDelegate next;
        private readonly IContentSecurityPolicyService contentSecurityPolicyService;

        public BackOfficeContentSecurityPolicyMiddleware(RequestDelegate next, IContentSecurityPolicyService contentSecurityPolicyService)
        {
            this.next = next;
            this.contentSecurityPolicyService = contentSecurityPolicyService;
        }

        /// <summary>
        /// Adds the CSP as a header for backoffice requests if enabled
        /// </summary>
        /// <param name="context">The current request context</param>
        public Task Invoke(HttpContext context)
        {
            // Only apply to /umbraco and /portal-login paths
            if (IsBackOfficePath(context.Request.Path))
            {
                var csp = contentSecurityPolicyService.GetBackOfficeContentSecurityPolicy();

                if (csp.Enabled)
                {
                    var headers = context.Response.Headers;
                    headers.Append(csp.Header, csp.Policy);
                }
            }

            return this.next(context);
        }

        /// <summary>
        /// Determines if the current path is a backoffice path
        /// </summary>
        /// <param name="path">The current path to check</param>
        /// <returns>True if this is a backoffice path; otherwise false</returns>
        private static bool IsBackOfficePath(PathString path)
        {
            if (!path.HasValue)
                return false;

            ReadOnlySpan<char> span = path.Value.AsSpan();

            return span.StartsWith("/umbraco", StringComparison.OrdinalIgnoreCase) ||
                   span.StartsWith("/portal-login", StringComparison.OrdinalIgnoreCase);
        }
    }
}
