using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Api.Attributes;
using Ph.EasyApply.Api.Filters;
using Ph.EasyApply.Api.Models;

namespace Ph.EasyApply.Api.Controllers
{
    /// <summary>
    /// Provides application API endpoints for sending candidate data to the configured CRM integration.
    /// </summary>
    /// <remarks>
    /// This requires the <c>Features:CrmCandidateCreation</c> flag to be enabled.
    /// </remarks>
    [ApiVersion(ApplicationApiConstants.Version.V1)]
    [ApiExplorerSettings(GroupName = ApplicationApiConstants.RouteGroup.Application)]
    [VersionedApplicationApiRoute(ApplicationApiConstants.Path.Application + "/" + ApplicationApiConstants.Path.Crm)]
    [ServiceFilter(typeof(ConditionalAntiforgeryFilter))]
    [ApiController]
    [Produces("application/json")]
    public sealed class CrmCandidateApiController : ControllerBase
    {
        private readonly ICandidateCrmService candidateCrmService;
        private readonly ILogger<CrmCandidateApiController> logger;
        private readonly IOptions<FeaturesConfig> featureConfig;

        public CrmCandidateApiController(ICandidateCrmService candidateCrmService, ILogger<CrmCandidateApiController> logger, IOptions<FeaturesConfig> featureConfig)
        {
            this.candidateCrmService = candidateCrmService;
            this.logger = logger;
            this.featureConfig = featureConfig;
        }

        /// <summary>
        /// Sends candidate data from the application flow to the configured CRM system.
        /// </summary>
        /// <param name="candidate">The candidate payload to send to CRM.</param>
        /// <returns>The CRM integration response.</returns>
        /// <remarks>
        /// This endpoint is optional and only works when <c>Features:CrmCandidateCreation</c> is enabled. Front ends
        /// typically call it after a successful application submission or CV parse when the implementation needs a parallel CRM flow.
        /// </remarks>
        [HttpPost(ApplicationApiConstants.Path.Candidates)]
        [ProducesResponseType(typeof(CrmResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<CrmResponse>> AddCandidateToCrm([FromBody] CandidateModel candidate)
        {
            if (featureConfig.Value.CrmCandidateCreation == false)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "CRM candidate creation disabled",
                    detail: "This feature is disabled.");
            }

            logger.LogDebug("Received candidate data: {candidate}", candidate);

            try
            {
                var response = await candidateCrmService.SendCandidateToCrmAsync(candidate);

                if (response.Success)
                {
                    return Ok(response);
                }

                return StatusCode(response.StatusCode, response);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred while adding the candidate data to the CRM: {candidate}", candidate);
                return Problem(
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "CRM candidate submission failed",
                    detail: "An error occurred whilst attempting to add candidate to CRM.");
            }
        }
    }
}
