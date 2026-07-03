using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;

namespace Ph.Modules.Middleware
{
    /// <summary>
    /// Used to add CSP to header of all responses, when configured
    /// </summary>
    /// <remarks>
    /// See https://developer.mozilla.org/en-US/docs/Web/HTTP/Headers/Content-Security-Policy
    /// </remarks>
    public sealed class ContentSecurityPolicyMiddleware
    {
        private readonly RequestDelegate next;
        private readonly IContentSecurityPolicyService contentSecurityPolicyService;
        private readonly IOptions<CspConfig> cspConfig;

        public ContentSecurityPolicyMiddleware(RequestDelegate next, IContentSecurityPolicyService contentSecurityPolicyService, IOptions<CspConfig> cspConfig)
        {
            this.next = next;
            this.contentSecurityPolicyService = contentSecurityPolicyService;
            this.cspConfig = cspConfig;
        }

        /// <summary>
        /// Adds the CSP as a header if enabled
        /// </summary>
        /// <param name="context">The current request context</param>
        public Task Invoke(HttpContext context)
        {
            if (this.cspConfig.Value.Frontend.Enabled)
            {
                // Ignore backend Umbraco requests as too difficult to deal with

                if (!IsIgnoredPath(context.Request.Path))
                {
                    var headers = context.Response.Headers;

                    string? nonce = cspConfig.Value.Frontend.UseNonce ? RandomNumberGenerator.GetString(choices: "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", length: 16) : null;

                    if (nonce != null)
                    {
                        context.Request.HttpContext.Items.Add(CspConfig.NonceScriptIdentifier, nonce);
                    }

                    var csp = contentSecurityPolicyService.GetContentSecurityPolicy(nonce);

                    headers.Append(csp.Header, csp.Policy);
                }
            }

            return this.next(context);
        }

        /// <summary>
        /// Gets paths that the CSP isn't added to (since it really only needs to go on HTML documents)
        /// </summary>
        /// <param name="path">The current path to check</param>
        /// <returns>True if this path is ignored; otherwise false</returns>
        /// <remarks>
        /// Uses span for performance
        /// </remarks>
        private static bool IsIgnoredPath(PathString path)
        {
            if (!path.HasValue)
                return false;

            if (path.Value == "/")
            {
                return false;
            }

            ReadOnlySpan<char> span = path.Value.AsSpan();

            return
                   span.StartsWith("/phb", StringComparison.OrdinalIgnoreCase) ||
                   span.StartsWith("/media", StringComparison.OrdinalIgnoreCase) ||
                   span.StartsWith("/umbraco", StringComparison.OrdinalIgnoreCase) ||
                   span.StartsWith("/JobsApi", StringComparison.OrdinalIgnoreCase) ||
                   span.StartsWith("/scripts", StringComparison.OrdinalIgnoreCase) ||
                   span.StartsWith("/images", StringComparison.OrdinalIgnoreCase) ||
                   span.StartsWith("/App_Plugins", StringComparison.OrdinalIgnoreCase) ||
                   span.Equals("/robots.txt", StringComparison.OrdinalIgnoreCase) ||
                   span.Equals("/sitemap.xml", StringComparison.OrdinalIgnoreCase) ||
                   span.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase) ||
                   span.StartsWith("/api/keepalive/ping", StringComparison.OrdinalIgnoreCase) ||
                   span.StartsWith("/portal-login", StringComparison.OrdinalIgnoreCase);
        }
    }
}
