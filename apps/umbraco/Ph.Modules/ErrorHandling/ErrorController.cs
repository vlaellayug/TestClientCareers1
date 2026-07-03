using System.Net;
using System.Text;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Extensions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Web;

namespace Ph.Modules.ErrorHandling
{
    /// <summary>
    /// Handles errors
    /// </summary>
    [Route("ServerError")]
    public sealed class ErrorController : Controller
    {
        private readonly ISiteService siteService;
        private readonly ILogger<ErrorController> logger;
        private readonly IUmbracoContextFactory umbracoContextFactory;
        private readonly SearchStateService searchState;
        private readonly AppCaches appCaches;
        private static readonly string[] IgnorePaths = ["/", "/umbraco/", "/App_Plugins/", "/App_Data/", "/phb/"];
        private const string ErrorViewPath = "~/Views/Error/Error.cshtml";
        private const string ErrorMessage = "<!doctype html><html lang=\"en-US\"><head><title>Error</title></head><body>We're very sorry but there is a problem accessing this service currently. Please try again later.</body></html>";

        public ErrorController(ISiteService siteService, ILogger<ErrorController> logger, IUmbracoContextFactory umbracoContextFactory, SearchStateService searchState, AppCaches appCaches)
        {
            this.siteService = siteService;
            this.logger = logger;
            this.umbracoContextFactory = umbracoContextFactory;
            this.searchState = searchState;
            this.appCaches = appCaches;
        }

        /// <summary>
        /// Custom server error 500 handler controller
        /// </summary>
        [Route("500")]
        [AcceptVerbs("GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult AppError()
        {
            // Keep existing 500 status
            Response.StatusCode = StatusCodes.Status500InternalServerError;

            try
            {
                var exceptionHandlerPathFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
                var requestFeature = Request.HttpContext.Features.Get<IHttpRequestFeature>();

                // Check for Cancellation immediately
                if (exceptionHandlerPathFeature?.Error is OperationCanceledException)
                {
                    // The user disconnected. There is no point logging an error or rendering a complex View they will never see.
                    // Returning "Empty" stops the server from doing more work.
                    return Empty;
                }

                if (requestFeature != null && (requestFeature.IsAMaliciousBot() || requestFeature.IsProbablyABot()))
                {
                    logger.LogDebug("Error 500 detected bot so returning simple 500 message");
                    return Content(ErrorMessage, "text/html", Encoding.UTF8);
                }

                if (exceptionHandlerPathFeature != null)
                {
                    // Smidge check
                    if (exceptionHandlerPathFeature.Endpoint?.DisplayName != null &&
                        exceptionHandlerPathFeature.Endpoint.DisplayName.StartsWith("Smidge.Nuglify.NuglifySourceMapController", StringComparison.InvariantCultureIgnoreCase))
                    {
                        return NotFound(exceptionHandlerPathFeature.Error.Message);
                    }

                    if (!searchState.IsThrottled)
                    {
                        LogServerError(exceptionHandlerPathFeature, requestFeature, this.HttpContext);
                    }
                }

                var model = this.GetErrorModel();
                model.ErrorUrl = requestFeature?.RawTarget ?? string.Empty;
                model.Heading = "Oops!";
                model.PageTitle = "500 Server Error";

                return View(ErrorViewPath, model);
            }
            catch
            {
                return Content(ErrorMessage, "text/html", Encoding.UTF8);
            }
        }

        /// <summary>
        /// Catch all for 404s that Umbraco doesn't handle
        /// </summary>
        [Route("404")]
        [AcceptVerbs("GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult AppNotFound()
        {
            // We want to check if the request originates from inside Umbraco backend or plugins - we don't want a fancy 404 page for these

            Response.StatusCode = StatusCodes.Status404NotFound;

            var requestFeature = Request.HttpContext.Features.Get<IHttpRequestFeature>();

            if (requestFeature != null)
            {
                if (requestFeature.IsAMaliciousBot() || requestFeature.IsProbablyABot())
                {
                    return NotFound();
                }

                if (IgnorePaths.Any(requestFeature.RawTarget.InvariantStartsWith))
                {
                    return NotFound($"The requested resource '{requestFeature.RawTarget}' was not found");
                }
            }

            // It's a page we handle, so get the 404 page for the site. Note this *won't* called the PageNotFoundController.

            var model = this.GetErrorModel();
            model.NotFound = true;
            model.ErrorUrl = requestFeature?.RawTarget ?? string.Empty;
            model.Heading = "Not Found";
            model.PageTitle = "404 Not Found";

            return View(ErrorViewPath, model);
        }

        /// <summary>
        /// Not Authorised
        /// </summary>
        [Route("401")]
        [AcceptVerbs("GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult NotAuthorized()
        {
            // This handles unauthorised

            Response.StatusCode = StatusCodes.Status401Unauthorized;

            var model = this.GetErrorModel();
            model.Heading = $"Not Authorized To View This Page";
            model.PageTitle = "Unauthorized";

            return View(ErrorViewPath, model);
        }

        /// <summary>
        /// Bad Request
        /// </summary>
        [Route("400")]
        [AcceptVerbs("GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult InvalidRequest()
        {
            Response.StatusCode = StatusCodes.Status400BadRequest; // ensure 400

            var requestFeature = Request.HttpContext.Features.Get<IHttpRequestFeature>();

            if (requestFeature != null && (requestFeature.IsAMaliciousBot() || requestFeature.IsProbablyABot()))
            {
                return BadRequest();
            }

            var model = GetErrorModel();
            model.Heading = "The request was invalid";
            model.PageTitle = "Bad Request";

            // This is populated by UseStatusCodePagesWithReExecute
            var reexecute = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
            if (reexecute != null)
            {
                var originalPath = reexecute.OriginalPathBase + reexecute.OriginalPath;
                var originalQuery = reexecute.OriginalQueryString;
                model.ErrorUrl = string.IsNullOrEmpty(originalQuery)
                    ? originalPath
                    : $"{originalPath}?{originalQuery}";
            }
            else
            {
                // Fallback (e.g., if the action was hit directly)
                model.ErrorUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;
            }

            return View(ErrorViewPath, model);
        }

        /// <summary>
        /// Actually OK
        /// </summary>
        [Route("200")]
        [AcceptVerbs("GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult ActuallyOK()
        {
            Response.StatusCode = StatusCodes.Status200OK;

            // This handles OK for weird scenarious where this may happen

            return Redirect("/");
        }

        /// <summary>
        /// Catch All for other status codes
        /// </summary>
        /// <param name="code">The HTTP status code</param>
        /// <returns></returns>
        [Route("{code:int}")]
        [AcceptVerbs("GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult CatchAll(int code)
        {
            // This handles any other code

            Response.StatusCode = code;

            var requestFeature = Request.HttpContext.Features.Get<IHttpRequestFeature>();

            if (requestFeature != null && (requestFeature.IsAMaliciousBot() || requestFeature.IsProbablyABot()))
            {
                return Content(ErrorMessage, "text/html", Encoding.UTF8);
            }

            var model = this.GetErrorModel();

            if (Enum.IsDefined(typeof(HttpStatusCode), code))
            {
                model.Heading = ((HttpStatusCode)code).ToString();
            }
            else
            {
                model.Heading = $"{code}";
            }

            model.PageTitle = model.Heading;

            return View(ErrorViewPath, model);
        }

        private void LogServerError(IExceptionHandlerPathFeature exceptionHandler, IHttpRequestFeature? requestFeature, HttpContext httpContext)
        {
            try
            {
                var request = httpContext.Request;

                if (request != null)
                {
                    string originIp = request.GetOriginIpAddress();
                    string fid = request.GetAzureFrontDoorID();
                    var browser = request.Headers.UserAgent;
                    var referer = request.Headers.Referer;
                    string endpoint = exceptionHandler.Endpoint?.DisplayName ?? exceptionHandler.Path;
                    string method = requestFeature?.Method ?? request.Method;
                    string protocol = request.Protocol;
                    string rawTarget = requestFeature?.RawTarget ?? request.Path.Value ?? string.Empty;
                    string cfRay = request.GetCloudFlareRayID();
                    string cfCountry = request.GetCloudFlareVisitorCountryCode();

                    logger.LogError(exceptionHandler.Error, "Server Error at {Endpoint} ({Path}): IP {IPAddress}, Agent: {UserAgent}, Referrer: {Referer}, Method: {Method}, Target: {Target}, Protocol: {Protocol}, FID: {FID}, CF-Ray: {CF-Ray}, CF-Country: {CF-Country}",
                        endpoint, exceptionHandler.Path, originIp, browser, referer, method, rawTarget, protocol, fid, cfRay, cfCountry);
                }
            }
            catch (Exception loggingEx)
            {
                // Fallback: If rich logging fails, ensure we at least record the original error and note that logging context failed.
                logger.LogError(exceptionHandler.Error, "Server Error occurred (Rich logging failed: {LoggingError})", loggingEx.Message);
            }
        }

        /// <summary>
        /// Gets the error model and populates the site stuff on first load
        /// </summary>
        private ErrorModel GetErrorModel()
        {
            return appCaches.RuntimeCache.GetUmbracoCacheItem<ErrorModel>("Ph.SiteErrorModel", GetModel) ?? new ErrorModel();

            ErrorModel GetModel()
            {
                using var _ = umbracoContextFactory.EnsureUmbracoContext();
                var settings = siteService.GetSiteSettings();

                return new ErrorModel()
                {
                    OrganisationName = settings.OrganisationName,
                    SiteName = settings.SiteName ?? "Careers Site"
                };
            }
        }
    }
}
