using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using Ph.JobAlerts.Models;
using Ph.JobAlerts.Services;

namespace Ph.JobAlerts.Controllers
{
    [ApiExplorerSettings(GroupName = "JobAlert")]
    [ApiAccess]
    [ApiVersion("1.0")]
    [VersionedContentApiRoute("jobalert")]
    public class JobAlertApiController : ApiControllerBase
    {
        private readonly ILogger<JobAlertApiController> logger;
        private readonly ISubscriptionService subscriptionService;
        private readonly ISignUpService signUpService;
        private readonly IOptions<FrontendConfig> frontendConfig;
        private readonly IOptions<FeaturesConfig> features;
        private readonly IDefaultLanguageService defaultLanguageService;

        public JobAlertApiController(ILogger<JobAlertApiController> logger, ISubscriptionService subscriptionService, ISignUpService signUpService, IOptions<FrontendConfig> frontendConfig, IOptions<FeaturesConfig> features, IHttpContextAccessor httpContextAccessor, IDefaultLanguageService defaultLanguageService) : base(httpContextAccessor)
        {
            this.logger = logger;
            this.subscriptionService = subscriptionService;
            this.signUpService = signUpService;
            this.frontendConfig = frontendConfig;
            this.features = features ?? throw new ArgumentNullException(nameof(features));
            this.defaultLanguageService = defaultLanguageService;
        }

        /// Used to handle the initial sign-up for job alerts
        /// </summary>
        /// <param name="form">The form data (posted as JSON)</param>
        /// <returns>A response</returns>
        [HttpPost("signup")]
        [ProducesResponseType(typeof(AlertResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(AlertResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Signup(SubscriptionFormModel form)
        {
            // Feature gate: when JobAlerts is disabled at the site level we don't want stale front-end forms to
            // silently create subscriber rows in a database that has no plan to email them. 404 reads as "this
            // endpoint doesn't exist on this site" — more honest than a friendly success-no-op.
            if (!features.Value.JobAlerts)
            {
                return NotFound();
            }

            if (form == null)
            {
                return BadRequest(new AlertResponse(false, "The form was empty"));
            }

            if (!form.IsValid())
            {
                return BadRequest(new AlertResponse(false, "Not all required form fields were completed"));
            }

            // Validate culture exists, fall back to default if not configured
            if (!defaultLanguageService.SiteHasLanguageConfigured(form.Culture))
            {
                form.Culture = defaultLanguageService.GetDefaultLanguageIsoCode();
            }

            var response = await this.signUpService.CreateNewSubscription(this.frontendConfig.Value.BaseUrl, form);

            return Ok(response);
        }


        [HttpPost("subscribe")]
        [ProducesResponseType(typeof(AlertResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(AlertResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Subscribe(SubscribeRequest request)
        {
            // Feature gate: paired with Signup above — if the feature is off, no path through the sign-up flow
            // (initial form OR verification/resubscribe click) should activate a subscription.
            if (!features.Value.JobAlerts)
            {
                return NotFound();
            }

            // Checks if the email address is valid format

            if (!SignUpService.IsValidEmailAddressFormat(request.Email, out string reason))
            {
                logger.LogWarning("Job Alert: Subscribe controller found invalid email address format for {email} - {reason}", request.Email, reason);

                return BadRequest(new AlertResponse(false, "Not a valid email address"));
            }

            // Checks if the subscription is valid and exists

            if (!Guid.TryParse(request.Id, out Guid subscriptionId))
            {
                logger.LogWarning("Job Alert: Subscribe controller found invalid subscription id format for {id}", request.Id);
                return BadRequest(new AlertResponse(false, "Invalid subscription identifier"));
            }

            IAlertResponse response;

            // We can either re-subscribe an old subscription or activate a new subscription

            if (request.Resubscribe)
            {
                response = await subscriptionService.ResubscribeSubscriptionAsync(subscriptionId, request.Email);
            }
            else
            {
                response = await subscriptionService.ActivateSubscriptionAsync(subscriptionId, request.Email);
            }

            if (response.Success == false)
            {
                logger.LogWarning("Job Alert: Subscribe controller failed to subscribe {email} - {message}", request.Email, response.Message);
                return BadRequest(new AlertResponse(false, response.Message));
            }

            return Ok(new AlertResponse(true, "Subscribed successfully"));
        }

        [HttpPost("unsubscribe")]
        [ProducesResponseType(typeof(AlertResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(AlertResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UnSubscribe(UnsubscribeRequest request)
        {
            // Checks if the email address is valid format

            if (!SignUpService.IsValidEmailAddressFormat(request.Email, out string reason))
            {
                logger.LogWarning("Job Alert: Unsubscribe controller found invalid email address format for {email} - {reason}", request.Email, reason);

                return BadRequest(new AlertResponse(false, "Not a valid email address"));
            }

            // Checks if the subscription is valid and exists

            if (!Guid.TryParse(request.Id, out Guid subscriptionId))
            {
                logger.LogWarning("Job Alert: Unsubscribe controller found invalid subscription id format for {id}", request.Id);
                return BadRequest(new AlertResponse(false, "Invalid subscription identifier"));
            }

            var response = await subscriptionService.UnsubscribeAsync(subscriptionId, request.Email, fromAll: false);


            if (response.Success == false)
            {
                logger.LogWarning("Job Alert: Subscribe controller failed to subscribe {email} - {message}", request.Email, response.Message);
                return BadRequest(new AlertResponse(false, response.Message));
            }

            return Ok(new AlertResponse(true, "Unsubscribed successfully"));
        }
    }
}
