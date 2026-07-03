using Microsoft.AspNetCore.Http;

namespace Ph.Modules.Favicon
{
    /// <summary>
    /// Intercepts requests for the Umbraco login page favicon and redirects to the site's configured favicon.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The Umbraco login page (/umbraco/login) loads before the Angular backoffice, so the JavaScript-based
    /// favicon injection doesn't apply there. This middleware catches requests to /umbraco/login/favicon.svg
    /// and redirects them to the favicon URL configured in Site Settings.
    /// </para>
    /// <para>
    /// Must be registered before UseUmbraco() but after BootUmbracoAsync() to intercept requests before
    /// Umbraco's static file handling while ensuring Umbraco services are available.
    /// </para>
    /// </remarks>
    public sealed class LoginFaviconMiddleware
    {
        private const string LoginFaviconPath = "/umbraco/login/favicon.svg";

        private readonly RequestDelegate next;

        public LoginFaviconMiddleware(RequestDelegate next)
        {
            this.next = next;
        }

        /// <summary>
        /// Processes the request. If it's a login favicon request and a custom favicon is configured,
        /// redirects to the custom favicon URL. Otherwise, passes the request to the next middleware.
        /// </summary>
        public async Task Invoke(HttpContext context, IFaviconService faviconService)
        {
            if (IsLoginFaviconRequest(context.Request.Path))
            {
                var faviconUrl = faviconService.GetFaviconUrl();

                if (!string.IsNullOrEmpty(faviconUrl))
                {
                    context.Response.Redirect(faviconUrl, permanent: false);
                    return;
                }
            }

            await next(context);
        }

        private static bool IsLoginFaviconRequest(PathString path)
        {
            return path.HasValue &&
                   path.Value.AsSpan().Equals(LoginFaviconPath, StringComparison.OrdinalIgnoreCase);
        }
    }
}
