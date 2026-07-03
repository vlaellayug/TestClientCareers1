using Microsoft.Extensions.Options;
using Ph.Ats.Greenhouse.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;

namespace Ph.Ats.Greenhouse.EasyApply
{
    /// <summary>
    /// Normalizes Greenhouse application behaviour into the generic application contract.
    /// </summary>
    public sealed class GreenhouseApplicationProviderAdapter : IApplicationProviderAdapter
    {
        private readonly GreenhouseApplicationFormBuilder formBuilder;
        private readonly GreenhouseApplicationSubmissionMapper submissionMapper;
        private readonly IGreenhouseJobBoardService greenhouseJobBoardService;
        private readonly GreenhouseListService greenhouseListService;

        public GreenhouseApplicationProviderAdapter(
            GreenhouseApplicationFormBuilder formBuilder,
            GreenhouseApplicationSubmissionMapper submissionMapper,
            IGreenhouseJobBoardService greenhouseJobBoardService,
            GreenhouseListService greenhouseListService)
        {
            this.formBuilder = formBuilder;
            this.submissionMapper = submissionMapper;
            this.greenhouseJobBoardService = greenhouseJobBoardService;
            this.greenhouseListService = greenhouseListService;
        }

        public ApplicationFormProvider Provider => ApplicationFormProvider.Greenhouse;

        public Task<ApplicationFormResponse> GetFormAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct) =>
            formBuilder.BuildAsync(sourceData, content, options, ct);

        public async Task<ApplicationLookupResponse> ResolveLookupAsync(string sourceKey, ApplicationLookupRequest request, string? languageCode, CancellationToken ct)
        {
            var options = sourceKey.ToLowerInvariant() switch
            {
                "educationschools" => await greenhouseListService.GetAllEducationSchools(request.SearchTerm, ct),
                "educationdegrees" => await greenhouseListService.GetAllEducationDegrees(request.SearchTerm, ct),
                "educationdisciplines" => await greenhouseListService.GetAllEducationDisciplines(request.SearchTerm, ct),
                _ => throw new NotSupportedException($"Lookup source '{sourceKey}' is not supported by the Greenhouse adapter.")
            };

            return new ApplicationLookupResponse
            {
                SourceKey = sourceKey,
                Options = options
                    .Select(x => new ApplicationOptionDto
                    {
                        Value = x.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        Label = x.Text
                    })
                    .ToList()
            };
        }

        public Task<ApplicationValidationResponse> ValidateAsync(string validatorKey, ApplicationValidationRequest request, string? languageCode, CancellationToken ct) =>
            throw new NotSupportedException("Greenhouse server-side validators are not supported by the current generic integration.");

        public Task<ApplicationStatusResponse> GetStatusAsync(string candidateId, string jobId, string? languageCode, CancellationToken ct) =>
            throw new NotSupportedException("Greenhouse status checks are not supported by the current integration.");

        public async Task<ApplicationSubmitResponse> SubmitAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            try
            {
                var payload = submissionMapper.Map(request);
                var response = await greenhouseJobBoardService.SubmitApplication(request.JobId, payload, ct);

                if (response.Success)
                {
                    return new ApplicationSubmitResponse
                    {
                        Success = true,
                        SubmissionId = request.SubmissionId,
                        CandidateId = request.CandidateId,
                        Message = response.Model?.Success ?? "Application submitted successfully.",
                        NextAction = "redirect"
                    };
                }

                if (response.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
                {
                    var upstreamError = response.ErrorMessage ?? response.Model?.Error ?? "Greenhouse rejected the application payload.";
                    var loweredError = upstreamError.ToLowerInvariant();

                    if (loweredError.Contains("not live") || loweredError.Contains("closed") || loweredError.Contains("not found"))
                    {
                        throw new ApplicationSubmissionException(
                            ApplicationSubmissionErrorCode.InvalidRequest,
                            "Sorry, this position has closed and is no longer accepting applications.");
                    }

                    throw new ApplicationSubmissionException(
                        ApplicationSubmissionErrorCode.UpstreamSubmitFailed,
                        "The application could not be accepted by Greenhouse.",
                        upstreamStatus: (int)response.StatusCode);
                }

                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.UpstreamSubmitFailed,
                    "The application could not be accepted by Greenhouse.",
                    upstreamStatus: (int)response.StatusCode);
            }
            catch (ApplicationSubmissionException)
            {
                throw;
            }
            catch (InvalidOperationException ex)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    ex.Message,
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["submission"] = [ex.Message]
                    },
                    innerException: ex);
            }
        }

        public Task<ApplicationRawSubmitPayloadResponse> GenerateRawPayloadAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                var payload = submissionMapper.Map(request);

                return Task.FromResult(new ApplicationRawSubmitPayloadResponse
                {
                    RawPayload = payload,
                    ContentType = "application/json",
                    Format = "json"
                });
            }
            catch (InvalidOperationException ex)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    ex.Message,
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["submission"] = [ex.Message]
                    },
                    innerException: ex);
            }
        }
    }
}
