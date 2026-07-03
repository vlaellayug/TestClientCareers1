using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Hosting;

namespace Ph.Modules.Middleware
{
    /// <summary>
    /// Used to cache static files outside of the Umbraco back office
    /// </summary>
    public sealed class StaticFileCacheMiddleware : IConfigureOptions<StaticFileOptions>
    {
        private static string? backOfficePath = null;

        public StaticFileCacheMiddleware(IOptions<GlobalSettings> globalSettings, IHostingEnvironment hostingEnvironment)
        {
            backOfficePath ??= globalSettings.Value.GetBackOfficePath(hostingEnvironment);
        }

        public void Configure(StaticFileOptions options)
            => options.OnPrepareResponse = ctx =>
            {
                // Exclude Umbraco backoffice assets
                if (ctx.Context.Request.Path.StartsWithSegments(backOfficePath) || ctx.Context.Response.HasStarted)
                {
                    return;
                }

                if (FilePathEqualsShortTermCacheFile(ctx.File.Name))
                {
                    ctx.Context.Response.Headers.Append(HeaderNames.CacheControl, "public,max-age=1800,s-maxage=1800");
                }
                else
                {
                    ctx.Context.Response.Headers.Append(HeaderNames.CacheControl, "public,max-age=31536000,s-maxage=31536000");
                }
            };

        /// <summary>
        /// Checks if the file path equals a file that should be cached for a short period of time
        /// </summary>
        /// <param name="filename">The filename to check</param>
        /// <returns>True if it matches; otherwise false</returns>
        /// <remarks>
        /// Uses span for performance
        /// </remarks>
        private static bool FilePathEqualsShortTermCacheFile(string filename)
        {
            ReadOnlySpan<char> span = filename.AsSpan();

            return span.Equals("robots.txt", StringComparison.OrdinalIgnoreCase) || span.Equals("sitemap.xml", StringComparison.OrdinalIgnoreCase);
        }
    }
}
