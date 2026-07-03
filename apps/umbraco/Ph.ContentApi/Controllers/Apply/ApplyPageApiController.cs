using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Services;
using Ph.JobsBoard.Apply;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;

namespace Ph.ContentApi.Controllers.Apply
{
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Apply)]
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("apply")]
    public class ApplyPageApiController : ContentApiControllerBase
    {
        private readonly Dictionary<ApplicationFormProvider, IApplyPageProvider> applyPageProviders;
        private readonly FeaturesConfig featureConfig;
        private readonly IApplicationDataService applicationDataService;

        public ApplyPageApiController(IHttpContextAccessor httpContextAccessor, IContentJsonSerializationService contentJsonSerializationService,
            IEnumerable<IApplyPageProvider> applyPageProviders, IOptions<FeaturesConfig> featureConfig, IDefaultLanguageService defaultLanguageService, IApplicationDataService applicationDataService, 
            IPublicAccessService publicAccessService, IPublishedUrlProvider publishedUrlProvider)
            : base(httpContextAccessor, contentJsonSerializationService, defaultLanguageService, publicAccessService, publishedUrlProvider)
        {
            this.applyPageProviders = applyPageProviders.ToDictionary(x => x.Provider);
            this.featureConfig = featureConfig.Value;
            this.applicationDataService = applicationDataService;
        }

        /// <summary>
        /// Used to get the currently configured application form page based on the ApplicationFormProvider setting.
        /// Also contains the link to the Success Page.
        /// </summary>
        /// <param name="acceptLanguage">The requested culture</param>
        [ProducesResponseType(typeof(ApiContent), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status501NotImplemented)]
        [HttpGet]
        public async Task<IActionResult> GetApplyPage([FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null)
        {
            var culture = DefaultLanguageService.SetCultureOrDefault(acceptLanguage);

            var formProvider = featureConfig.ApplicationFormProvider; // fetches the currently configured form provider from app settings

            return await GetApplyPageAsync(formProvider, culture);
        }

        private async Task<IActionResult> GetApplyPageAsync(ApplicationFormProvider formProvider, string culture)
        {
            if (formProvider == ApplicationFormProvider.None)
            {
                return Problem(
                    detail: "The application form provider is not configured in appSettings (Ph:Features:ApplicationFormProvider).",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Application forms are disabled"
                );
            }

            if (!applyPageProviders.TryGetValue(formProvider, out var applyPageProvider))
            {
                return Problem(
                    detail: $"Cannot find an application form provider for '{formProvider}'.",
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Invalid application form provider"
                );
            }

            return await ProcessApplyPageAsync(applyPageProvider, culture);
        }

        /// <summary>
        /// Gets the short-lived application completion data used to personalize the thank-you page.
        /// </summary>
        /// <param name="applicationId">The application identifier returned by the submission API.</param>
        /// <param name="hash">The completion hash returned by the submission API.</param>
        [ProducesResponseType(typeof(ApplicationCompletionDataResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpGet("completed")]
        public IActionResult GetApplicationCompletedData([FromQuery] string applicationId, [FromQuery(Name = "h")] string hash)
        {
            if (string.IsNullOrWhiteSpace(applicationId) || string.IsNullOrWhiteSpace(hash))
            {
                return Problem(
                    detail: "Both applicationId and h are required.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Missing application completion parameters");
            }

            if (!applicationDataService.TryGetApplicationData(applicationId, out var applyData) || applyData == null)
            {
                return Problem(
                    detail: "No matching application completion data was found.",
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Application completion data not found");
            }

            if (!applicationDataService.ValidateChecksum(applyData, hash))
            {
                return Problem(
                    detail: "Cannot verify the integrity of the application completion data.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid application completion hash");
            }

            return Ok(new ApplicationCompletionDataResponse
            {
                ApplicationId = applyData.ApplicationId,
                JobId = applyData.JobId,
                JobReference = applyData.JobReference,
                JobTitle = applyData.JobTitle,
                FirstName = applyData.FirstName,
                LastName = applyData.LastName,
                Success = applyData.Success,
                Message = applyData.Message,
                CandidateId = applyData.AdditionalData?.GetValueOrDefault("candidateId")
            });
        }

        /// <summary>
        /// Fetches and processes the configured application page based on the provided resolver and culture.
        /// Attaches the success page and shared properties before serialization.
        /// </summary>
        /// <param name="applyPageProvider">The provider-specific application page resolver.</param>
        /// <param name="culture">The culture</param>
        /// <returns>An action result</returns>
        private async Task<IActionResult> ProcessApplyPageAsync(IApplyPageProvider applyPageProvider, string culture)
        {
            try
            {
                var alias = applyPageProvider.ContentTypeAlias;
                var content = applyPageProvider.GetApplyPage(culture);

                if (content == null)
                {
                    return Problem(
                        detail: $"Could not find an application form page for alias '{alias}' and language '{culture}' (the page needs to be created and published).",
                        statusCode: StatusCodes.Status501NotImplemented,
                        title: "Application form page not found");
                }

                // Handle Success Page mapping
                content.SuccessPage = content.FirstChild<ApplicationCompletedPage>();

                if (content.SuccessPage == null)
                {
                    return Problem(
                      detail: $"You must ensure that the application page has a published child page of type 'applicationCompleted' ({culture}) to send the candidate to after submission.",
                      statusCode: StatusCodes.Status501NotImplemented,
                      title: $"No application completed success page for '{culture}' found"
                  );
                }

                content.SuccessPageContent = ContentJsonSerializationService.SerializeToBasicModel(content.SuccessPage);

                var json = await ContentJsonSerializationService.SerializeToModelAsync(content);

                return Ok(json);
            }
            catch (InvalidOperationException ex)
            {
                return Problem(
                    detail: ex.Message,
                    statusCode: StatusCodes.Status501NotImplemented,
                    title: $"No published content found for culture '{culture}'"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: ex.Message,
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "An error occurred while processing the application form page"
                );
            }
        }
    }
}
