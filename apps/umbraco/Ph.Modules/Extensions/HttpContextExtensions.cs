using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts;

namespace Ph.Modules.Extensions
{
    /// <summary>
    /// Extension methods for HttpContext.
    /// </summary>
    public static class HttpContextExtensions
    {
        /// <summary>
        /// Gets the culture from the Accept-Language header, or returns the default language ISO code.
        /// </summary>
        /// <param name="httpContext">The HTTP context.</param>
        /// <param name="defaultLanguageService">The default language service.</param>
        /// <returns>The culture code (e.g., "en-US").</returns>
        public static string GetCulture(this HttpContext httpContext, IDefaultLanguageService defaultLanguageService)
        {
            var acceptLanguage = httpContext.Request.Headers[ApiConstants.Header.AcceptLanguage].ToString();

            return defaultLanguageService.GetCultureFromHeaderOrDefault(acceptLanguage);
        }
    }
}
