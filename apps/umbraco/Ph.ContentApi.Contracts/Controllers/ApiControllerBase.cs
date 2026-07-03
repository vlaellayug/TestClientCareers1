using System.Net;
using System.Net.Mime;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Configuration;
using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Api.Common.Attributes;

namespace Ph.ContentApi.Contracts.Controllers
{
    [ApiController]
    [MapToApi(ContentApiConfig.ApiName)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [Produces(MediaTypeNames.Application.Json)]
    [ApiAccess]
    public abstract class ApiControllerBase : Controller
    {
        private readonly IHttpContextAccessor httpContextAccessor;

        protected ApiControllerBase(IHttpContextAccessor httpContextAccessor)
        {
            this.httpContextAccessor = httpContextAccessor;
        }

        protected string? GetHeaderValue(string headerName) => this.httpContextAccessor.HttpContext?.Request.Headers[headerName];

        /// <summary>
        /// Creates a standardized internal error response. Logs the exception details server-side
        /// and returns a generic message to the client.
        /// </summary>
        /// <param name="logger">The logger instance to use for logging the exception.</param>
        /// <param name="ex">The exception that occurred.</param>
        /// <param name="operation">A description of the operation that failed (for logging context).</param>
        /// <returns>A 500 Internal Server Error response with a generic error message.</returns>
        protected IActionResult InternalError(ILogger logger, Exception ex, string operation)
        {
            logger.LogError(ex, "Error during {Operation}", operation);
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                code = "INTERNAL_ERROR",
                message = "An unexpected error occurred. Please try again later."
            });
        }

        /// <summary>
        /// Maximum number of IDs allowed in a single request for collection endpoints.
        /// </summary>
        protected const int MaxCollectionSize = 100;

        protected static string DecodePath(string path)
        {
            // OpenAPI does not allow reserved chars as "in:path" parameters, so clients based on the Swagger JSON will URL
            // encode the path. Normally, ASP.NET Core handles that encoding with an automatic decoding - apparently just not
            // for forward slashes, for whatever reason... so we need to deal with those. Hopefully this will be addressed in
            // an upcoming version of ASP.NET Core.
            // See also https://github.com/dotnet/aspnetcore/issues/11544
            if (path.Contains("%2F", StringComparison.OrdinalIgnoreCase))
            {
                path = WebUtility.UrlDecode(path);
            }

            return path;
        }
    }
}
