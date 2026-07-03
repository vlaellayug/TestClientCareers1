using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Ph.BasePackage.Extensions;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Use for manipulating or generating URIs (URLs)
    /// </summary>
    public static class UriHelper
    {
        /// <summary>
        /// Gets what we use when we need an "empty" URI
        /// </summary>
        public static readonly Uri EmptyUri = new("ph:#");

        /// <summary>
        /// Gets the base URL for the current site (eg. http://www.localhost )
        /// </summary>
        /// <returns>A string representing the full base URL</returns>
        /// <param name="httpContext">The HTTP Context</param>
        public static string GetBaseUrlForSite(HttpContext httpContext)
        {
            ArgumentNullException.ThrowIfNull(httpContext);

            return GetBaseUrlForSite(httpContext.Request);
        }

        /// <summary>
        /// Gets the base URL for the current site (eg. http://www.localhost )
        /// </summary>
        public static string GetBaseUrlForSite(HttpRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            Uri url = new Uri(request.GetDisplayUrl());
            string scheme = url.Scheme;

            if (scheme != "https" && request.IsForwardedSecureRequest())
            {
                scheme = "https";
            }

            return string.Format("{0}://{1}{2}", scheme, url.Host, url.IsDefaultPort ? string.Empty : ":" + url.Port);
        }

        /// <summary>
        /// Gets the Base URI for the current site
        /// </summary>
        /// <param name="httpContext">The HTTP Context</param>
        /// <returns>A URI representing the base URI</returns>
        public static Uri GetBaseUriForSite(HttpContext httpContext)
        {
            return new Uri(GetBaseUrlForSite(httpContext));
        }

        /// <summary>
        /// Makes a relative URL into an absolute URI
        /// </summary>
        /// <param name="relativeUrl">The relative URL</param>
        /// <param name="httpContext">The HTTP Context</param>
        /// <returns>A full absolute URI</returns>
        public static Uri MakeAbsoluteUri(string relativeUrl, HttpContext httpContext)
        {
            return new Uri(GetBaseUriForSite(httpContext), relativeUrl);
        }

        /// <summary>
        /// Makes a relative URL into an absolute URL
        /// </summary>
        /// <param name="relativeUrl">The relative URL</param>
        /// <param name="httpContext">The HTTP Context</param>
        /// <returns>A full absolute URL</returns>
        public static string MakeAbsoluteUrl(string relativeUrl, HttpContext httpContext)
        {
            return new Uri(GetBaseUriForSite(httpContext), relativeUrl).ToString();
        }

        /// <summary>
        /// Makes an absolute URL by combining the relative and base URLs together
        /// </summary>
        /// <param name="relativeUrl">The relative URL</param>
        /// <param name="baseUrl">The base URL</param>
        /// <returns>An absolute URL</returns>
        public static string MakeAbsoluteUrl(string relativeUrl, string baseUrl)
        {
            return new Uri(new Uri(baseUrl), relativeUrl).ToString();
        }

        /// <summary>
        /// Resolves the redirect URL relative to the current URL without using Uri objects.
        /// </summary>
        /// <param name="currentUrl">The current full URL.</param>
        /// <param name="redirectUrl">The redirect URL, which may be relative.</param>
        /// <returns>The absolute redirect URL.</returns>
        public static string ResolveRedirectUrl(string currentUrl, string redirectUrl)
        {
            if (string.IsNullOrEmpty(redirectUrl))
            {
                return "/";
            }

            // If redirectUrl starts with '/', it's relative to the root
            if (redirectUrl.StartsWith('/'))
            {
                return redirectUrl;
            }

            // If redirectUrl starts with "http://" or "https://", it's absolute
            if (redirectUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                redirectUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                return redirectUrl;
            }

            // Otherwise, it's relative to the current path
            // Ensure currentUrl ends with '/'
            string baseUrl = currentUrl;

            if (!currentUrl.EndsWith('/'))
            {
                // Determine if currentUrl has a path
                int pathStart = currentUrl.IndexOf('/', currentUrl.IndexOf("://", StringComparison.OrdinalIgnoreCase) + 3);
                if (pathStart == -1)
                {
                    // No path, append '/'
                    baseUrl += "/";
                }
                else
                {
                    // Has path, trim everything after the last '/' to get the directory
                    int lastSlash = currentUrl.LastIndexOf('/');
                    baseUrl = currentUrl[..(lastSlash + 1)];
                }
            }

            return string.Concat(baseUrl, redirectUrl);
        }


        /// <summary>
        /// Extracts the path component from a given URL string.
        /// </summary>
        /// <param name="url">The URL string.</param>
        /// <returns>The path component of the URL.</returns>
        public static string GetPathFromUrl(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return "/";
            }

            int pathStart = url.IndexOf("://", StringComparison.OrdinalIgnoreCase);

            if (pathStart >= 0)
            {
                pathStart = url.IndexOf('/', pathStart + 3);
            }
            else
            {
                pathStart = url.IndexOf('/');
            }

            return pathStart >= 0 ? url[pathStart..] : "/";
        }
    }
}