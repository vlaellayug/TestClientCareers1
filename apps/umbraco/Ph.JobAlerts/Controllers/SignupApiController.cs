using System.Net.Mime;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Http;
using Ph.JobAlerts.Models;
using Ph.JobAlerts.Services;
using Umbraco.Cms.Web.Common.Controllers;

namespace Ph.JobAlerts.Controllers
{
    /// <summary>
    /// Controller that handles new job alert sign-ups
    /// </summary>
    [Route("JobAlertsApi/[action]")]
    [InternalRequestsOnly]
    [AutoValidateAntiforgeryToken]
    [Produces(MediaTypeNames.Application.Json)]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public sealed class SignupApiController : UmbracoApiController
    {
        private readonly ISignUpService signUpService;
        private readonly IOptions<FeaturesConfig> features;
        private readonly ILogger<SignupApiController> logger;

        public SignupApiController(ISignUpService signUpService, IOptions<FeaturesConfig> features, ILogger<SignupApiController> logger)
        {
            this.signUpService = signUpService ?? throw new ArgumentNullException(nameof(signUpService));
            this.features = features ?? throw new ArgumentNullException(nameof(features));
            this.logger = logger;
        }

        /// <summary>
        /// Handles the initial sign-up for job alerts
        /// </summary>
        /// <remarks>POST /JobAlertsApi/SignUp</remarks>
        [HttpPost]
        [Consumes(MediaTypeNames.Application.Json)]
        [RequestSizeLimit(8 * 1024)] // 8 KB is plenty for this payload
        public async Task<ActionResult<AlertResponse>> SignUp([FromBody] SubscriptionFormModel? form, CancellationToken ct = default)
        {
            // If the feature is disabled at the site level, present as if the endpoint doesn't exist. Returning
            // 404 (rather than a friendly success-no-op) prevents new subscriber records being silently created
            // in the DB on a site that has no plan to send to them — useful for GDPR / data-minimisation reasons
            // when a stale front-end form still POSTs to /JobAlertsApi/SignUp.
            if (!features.Value.JobAlerts)
            {
                return NotFound();
            }

            // Enforce JSON: reject if content-type is wrong (prevents CSRF via form posts if AF is misconfigured)
            if (!Request.ContentType?.StartsWith(MediaTypeNames.Application.Json, StringComparison.OrdinalIgnoreCase) ?? true)
            {
                return BadRequest(Problem(title: "Unsupported content type", detail: "Use application/json."));
            }

            if (form is null)
            {
                return BadRequest(new AlertResponse(false, "Empty payload"));
            }

            // Basic validation sanity checks (we do more in the service layer)
            if (!form.IsValid())
            {
                return BadRequest(new AlertResponse(false, "Validation failed"));
            }

            // Cheap abuse checks
            if (Request.IsProbablyABot())
            {
                LogBlocked("Suspected bot", form.Email, Request.GetUserAgent());
                return Unauthorized(new AlertResponse(false, "Invalid request"));
            }

            try
            {
                var response = await signUpService.CreateNewSubscription(Request.GetBaseUri(), form, ct);

                if (response.Success)
                {
                    return Ok(response);
                }
                else
                {
                    return BadRequest(response);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return StatusCode(StatusCodes.Status499ClientClosedRequest);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Job Alert: exception creating subscription");
                return StatusCode(StatusCodes.Status500InternalServerError, new AlertResponse(false, "Something went wrong. Please try again."));
            }
        }

        private void LogBlocked(string reason, string? email, string? agent)
        {
            logger.LogDebug("Job Alert: {reason} - blocked signup email: {Email} UA: {Agent}", reason, email, agent);
        }
    }
}
