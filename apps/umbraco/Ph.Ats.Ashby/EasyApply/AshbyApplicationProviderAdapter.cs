using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Ph.Ats.Ashby.Models;
using Ph.Ats.Ashby.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;
using Ph.Rest;

namespace Ph.Ats.Ashby.EasyApply
{
    /// <summary>
    /// Normalizes Ashby application behaviour into the generic application contract.
    /// </summary>
    public sealed class AshbyApplicationProviderAdapter : IApplicationProviderAdapter
    {
        private const int ApplicationInfoRetryCount = 3;
        private static readonly TimeSpan ApplicationInfoRetryDelay = TimeSpan.FromMilliseconds(500);

        private readonly AshbyApplicationFormBuilder formBuilder;
        private readonly AshbyApplicationSubmissionMapper submissionMapper;
        private readonly IAshbyFormService formService;
        private readonly ILogger<AshbyApplicationProviderAdapter> logger;

        public AshbyApplicationProviderAdapter(
            AshbyApplicationFormBuilder formBuilder,
            AshbyApplicationSubmissionMapper submissionMapper,
            IAshbyFormService formService,
            ILogger<AshbyApplicationProviderAdapter> logger)
        {
            this.formBuilder = formBuilder;
            this.submissionMapper = submissionMapper;
            this.formService = formService;
            this.logger = logger;
        }

        public ApplicationFormProvider Provider => ApplicationFormProvider.Ashby;

        public Task<ApplicationFormResponse> GetFormAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct) =>
            formBuilder.BuildAsync(sourceData, content, options, ct);

        public Task<ApplicationLookupResponse> ResolveLookupAsync(string sourceKey, ApplicationLookupRequest request, string? languageCode, CancellationToken ct) =>
            throw new NotSupportedException($"Lookup source '{sourceKey}' is not supported by the Ashby adapter.");

        public Task<ApplicationValidationResponse> ValidateAsync(string validatorKey, ApplicationValidationRequest request, string? languageCode, CancellationToken ct) =>
            throw new NotSupportedException("Ashby server-side validators are not supported by the current generic integration.");

        public Task<ApplicationStatusResponse> GetStatusAsync(string candidateId, string jobId, string? languageCode, CancellationToken ct) =>
            throw new NotSupportedException("Ashby status checks are not supported by the current integration.");

        public async Task<ApplicationSubmitResponse> SubmitAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            try
            {
                var submission = submissionMapper.Map(request);

                var submitResponse = await formService.SubmitApplicationForm(submission.ApplicationForm, ct);

                if (!submitResponse.Success || submitResponse.Model is null)
                {
                    ThrowMappedSubmitFailure(submitResponse);
                }

                if (submitResponse.Model.Blocked)
                {
                    throw new ApplicationSubmissionException(
                        ApplicationSubmissionErrorCode.AlreadyApplied,
                        submitResponse.Model.BlockMessageForCandidateHtml ?? "Sorry, this application could not be accepted.");
                }

                var submittedFormInstanceId = submitResponse.Model.ResolvedSubmittedFormInstanceId;
                if (string.IsNullOrWhiteSpace(submittedFormInstanceId))
                {
                    throw new ApplicationSubmissionException(
                        ApplicationSubmissionErrorCode.UpstreamSubmitFailed,
                        $"Ashby applicationForm.submit did not return a submittedFormInstanceId. Response: {submitResponse.Json ?? submitResponse.ErrorMessage ?? "No response body available."}",
                        upstreamStatus: (int)submitResponse.StatusCode);
                }

                string? applicationId = null;
                string? candidateId = request.CandidateId;

                // Resolve the real Ashby applicationId from submittedFormInstanceId. This is needed for
                // both the survey fan-out and for the response we return to the caller — the
                // submittedFormInstanceId is not a valid applicationId and cannot be used to look up
                // the application later via application.info. Always resolve, even if there are no
                // surveys to submit, so the dashboard / downstream lookups have a canonical id.
                var infoResponse = await GetApplicationInfoWithRetryAsync(submittedFormInstanceId, ct);
                if (!infoResponse.Success || infoResponse.Model is null)
                {
                    logger.LogWarning("Ashby application.info lookup failed after submit: {Error}. Falling back to submittedFormInstanceId in the response and skipping survey submissions.", infoResponse.ErrorMessage);
                }
                else
                {
                    applicationId = infoResponse.Model.Id;
                    candidateId = infoResponse.Model.ResolvedCandidateId;

                    if (submission.Surveys.Count > 0)
                    {
                        if (string.IsNullOrWhiteSpace(applicationId) || string.IsNullOrWhiteSpace(candidateId))
                        {
                            logger.LogWarning("Ashby application.info did not return both applicationId and candidateId after submit. Skipping survey submissions. Response: {Response}",
                                infoResponse.Json ?? infoResponse.ErrorMessage ?? "No response body available.");
                        }
                        else
                        {
                            foreach (var survey in submission.Surveys)
                            {
                                var surveyResponse = await formService.SubmitSurvey(applicationId, candidateId, survey, ct);
                                if (!surveyResponse.Success)
                                {
                                    logger.LogWarning("Ashby surveySubmission.create failed for survey {SurveyId}: {Error}. Response: {Response}. SubmittedValueKeys: {SubmittedValueKeys}",
                                        survey.SurveyFormDefinitionId,
                                        surveyResponse.ErrorMessage,
                                        surveyResponse.Json ?? "No response body available.",
                                        string.Join(", ", GetSubmittedValueKeys(survey.SubmittedValuesJson)));
                                }
                            }
                        }
                    }
                }

                return new ApplicationSubmitResponse
                {
                    Success = true,
                    ApplicationId = applicationId ?? submittedFormInstanceId,
                    SubmissionId = request.SubmissionId,
                    CandidateId = candidateId,
                    Message = "Application submitted successfully.",
                    NextAction = "redirect"
                };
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
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { ["submission"] = [ex.Message] },
                    innerException: ex);
            }
        }

        private async Task<ResponseWrapper<AshbyApplicationInfo>> GetApplicationInfoWithRetryAsync(string submittedFormInstanceId, CancellationToken ct)
        {
            ResponseWrapper<AshbyApplicationInfo>? response = null;

            for (var attempt = 1; attempt <= ApplicationInfoRetryCount; attempt++)
            {
                response = await formService.GetApplicationInfo(submittedFormInstanceId, ct);

                if (response.Success || !IsSubmittedFormInstanceNotFound(response))
                {
                    return response;
                }

                if (attempt < ApplicationInfoRetryCount)
                {
                    await Task.Delay(ApplicationInfoRetryDelay * attempt, ct);
                }
            }

            return response!;
        }

        private static bool IsSubmittedFormInstanceNotFound(ResponseWrapper<AshbyApplicationInfo> response)
        {
            return response.ErrorMessage?.Contains("submitted_form_instance_not_found", StringComparison.OrdinalIgnoreCase) == true;
        }

        private static List<string> GetSubmittedValueKeys(string submittedValuesJson)
        {
            var submittedValues = JsonNode.Parse(submittedValuesJson)?.AsObject();
            return submittedValues?.Select(kvp => kvp.Key).ToList() ?? [];
        }

        public Task<ApplicationRawSubmitPayloadResponse> GenerateRawPayloadAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            var payload = submissionMapper.MapToDiagnosticJson(request);

            return Task.FromResult(new ApplicationRawSubmitPayloadResponse
            {
                RawPayload = payload,
                ContentType = "application/json",
                Format = "json"
            });
        }

        [DoesNotReturn]
        private static void ThrowMappedSubmitFailure(ResponseWrapper<AshbySubmitResponse> response)
        {
            var error = response.ErrorMessage ?? "The application could not be accepted by Ashby.";
            var lowered = error.ToLowerInvariant();

            if (lowered.Contains("not published") || lowered.Contains("not_published") || lowered.Contains("closed"))
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    "Sorry, this position has closed and is no longer accepting applications.");
            }

            throw new ApplicationSubmissionException(
                ApplicationSubmissionErrorCode.UpstreamSubmitFailed,
                error,
                upstreamStatus: (int)response.StatusCode);
        }
    }
}
