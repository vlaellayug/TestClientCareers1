using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Primitives;

namespace Ph.BasePackage.Http
{
    /// <summary>
    /// Web API Controller Filter attribute that only allows requests that set the header "x-ph" with the value "internal"
    /// Any other requests will result in a 404 status code being returned.
    /// </summary>
    public sealed class InternalRequestsOnlyAttribute : ActionFilterAttribute
    {
        private static readonly BadRequestResult BadRequest = new();

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var req = context.HttpContext.Request;
            var res = context.HttpContext.Response;

            // Require custom header AND same-origin
            if (req.Headers.TryGetValue("x-ph", out var v) && v.Contains("internal") && IsSameOrigin(req))
            {
                // set *response* headers
                res.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
                res.Headers.Vary = "Origin"; // helpful for caches
                return;
            }

            context.Result = BadRequest;
        }

        private static bool IsSameOrigin(HttpRequest req)
        {
            if (req.Headers.TryGetValue("Sec-Fetch-Site", out var sameSite) && sameSite.Equals("same-origin"))
                return true;

            // Prefer Origin, then fallback to Referer
            if (req.Headers.TryGetValue("Origin", out var origin) && !StringValues.IsNullOrEmpty(origin))
                return Uri.TryCreate(origin!, UriKind.Absolute, out var o) &&
                       string.Equals($"{req.Scheme}://{req.Host}", $"{o.Scheme}://{o.Authority}", StringComparison.OrdinalIgnoreCase);

            if (req.Headers.TryGetValue("Referer", out var referer) && !StringValues.IsNullOrEmpty(referer))
                return Uri.TryCreate(referer!, UriKind.Absolute, out var r) &&
                       string.Equals(req.Host.ToString(), r.Authority, StringComparison.OrdinalIgnoreCase) &&
                       string.Equals(req.Scheme, r.Scheme, StringComparison.OrdinalIgnoreCase);

            return false; // no Origin/Referer? treat as cross-site
        }
    }
}
