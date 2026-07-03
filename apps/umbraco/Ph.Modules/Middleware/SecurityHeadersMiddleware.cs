using Microsoft.AspNetCore.Http;

namespace Ph.Modules.Middleware
{
    /// <summary>
    /// Used to add additional security headers and request filtering.
    /// Replaces IIS web.config security settings for Linux App Service compatibility.
    /// </summary>
    /// <remarks>
    /// See https://securityheaders.com/
    /// and https://cheatsheetseries.owasp.org/cheatsheets/HTTP_Headers_Cheat_Sheet.html
    /// and https://developer.mozilla.org/en-US/docs/Web/HTTP/Headers/Permissions-Policy
    /// </remarks>
    public sealed class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate next;

        /// <summary>
        /// Hidden path segments that should return 404 (equivalent to web.config hiddenSegments)
        /// </summary>
        private static readonly string[] HiddenSegments = [".git", "node_modules", "vendor"];

        /// <summary>
        /// HTTP methods that are blocked (equivalent to web.config denied verbs)
        /// </summary>
        private static readonly string[] BlockedMethods = ["TRACE", "TRACK", "DEBUG"];

        public SecurityHeadersMiddleware(RequestDelegate next)
        {
            this.next = next;
        }

        public async Task Invoke(HttpContext context)
        {
            // Block dangerous HTTP methods (equivalent to web.config <verbs>)
            if (IsBlockedMethod(context.Request.Method))
            {
                context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
                return;
            }

            // Block access to hidden segments (equivalent to web.config <hiddenSegments>)
            if (ContainsHiddenSegment(context.Request.Path))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            if (!context.Response.HasStarted)
            {
                var headers = context.Response.Headers;

                // Remove headers that reveal server information (equivalent to web.config removeServerHeader and customHeaders)
                headers.Remove("X-Powered-By");
                headers.Remove("Server");

                headers.Append("Permissions-Policy", "geolocation=(self), accelerometer=(), camera=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=(), midi=()");
                headers.Append("X-Permitted-Cross-Domain-Policies", "none");
                headers.Append("Cross-Origin-Opener-Policy", "same-origin");

                // even in Production we want to stop these files being indexed
                if (context.Request.Path.StartsWithSegments("/umbraco", StringComparison.OrdinalIgnoreCase) ||
                    context.Request.Path.StartsWithSegments("/App_Plugins", StringComparison.OrdinalIgnoreCase) ||
                    context.Request.Path.StartsWithSegments("/scripts", StringComparison.OrdinalIgnoreCase))
                {
                    headers.TryAdd("X-Robots-Tag", "noindex");
                    headers.TryAdd("Cross-Origin-Resource-Policy", "same-origin");
                }
            }

            await this.next(context);
        }

        private static bool IsBlockedMethod(string method)
        {
            foreach (var blocked in BlockedMethods)
            {
                if (string.Equals(method, blocked, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ContainsHiddenSegment(PathString path)
        {
            if (!path.HasValue)
            {
                return false;
            }

            var pathValue = path.Value;
            foreach (var segment in HiddenSegments)
            {
                // Check for /segment/ or /segment at end of path
                if (pathValue.Contains($"/{segment}/", StringComparison.OrdinalIgnoreCase) ||
                    pathValue.EndsWith($"/{segment}", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}