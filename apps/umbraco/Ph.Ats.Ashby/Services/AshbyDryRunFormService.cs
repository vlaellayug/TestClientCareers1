using System.Net;
using Microsoft.Extensions.Logging;
using Ph.Ats.Ashby.Models;
using Ph.Rest;

namespace Ph.Ats.Ashby.Services
{
    /// <summary>
    /// Dev-only <see cref="IAshbyFormService"/> that delegates reads to a real <see cref="AshbyFormService"/>
    /// but short-circuits the write methods (<see cref="SubmitApplicationForm"/>, <see cref="GetApplicationInfo"/>,
    /// <see cref="SubmitSurvey"/>). Used when only a production Ashby API key is available and we don't want
    /// applications to land in the live ATS during local testing.
    /// </summary>
    public sealed class AshbyDryRunFormService : IAshbyFormService
    {
        private readonly AshbyFormService inner;
        private readonly ILogger<AshbyDryRunFormService> logger;

        public AshbyDryRunFormService(AshbyFormService inner, ILogger<AshbyDryRunFormService> logger)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public Task<ResponseWrapper<AshbyJobForm>> GetJobForm(string id, CancellationToken cancellationToken = default) =>
            inner.GetJobForm(id, cancellationToken);

        public Task<ResponseWrapper<AshbySubmitResponse>> SubmitApplicationForm(AshbyApplicationFormPayload payload, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(payload);

            var fakeId = $"dryrun-{Guid.NewGuid():N}";
            var fileSummary = string.Join(", ", payload.FileParts.Select(p => $"{p.FileName} ({p.Bytes.Length}B {p.ContentType})"));

            logger.LogInformation(
                "[Ashby DRY RUN] applicationForm.submit suppressed for jobPostingId={JobPostingId}. SubmittedFormInstanceId={FakeId}. Files=[{Files}]. ApplicationForm JSON: {ApplicationForm}",
                payload.JobPostingId, fakeId, fileSummary, payload.ApplicationFormJson);

            return Task.FromResult(new ResponseWrapper<AshbySubmitResponse>
            {
                Success = true,
                StatusCode = HttpStatusCode.OK,
                Model = new AshbySubmitResponse
                {
                    SubmittedFormInstanceId = fakeId,
                    Blocked = false
                }
            });
        }

        public Task<ResponseWrapper<AshbyApplicationInfo>> GetApplicationInfo(string submittedFormInstanceId, CancellationToken cancellationToken = default)
        {
            // The submittedFormInstanceId is a synthetic value from SubmitApplicationForm — Ashby wouldn't
            // recognise it. Fabricate matching application + candidate ids so the survey fan-out can proceed.
            var applicationId = $"dryrun-app-{Guid.NewGuid():N}";
            var candidateId = $"dryrun-cand-{Guid.NewGuid():N}";

            logger.LogInformation(
                "[Ashby DRY RUN] application.info suppressed. SubmittedFormInstanceId={SubmittedFormInstanceId} -> ApplicationId={ApplicationId}, CandidateId={CandidateId}",
                submittedFormInstanceId, applicationId, candidateId);

            return Task.FromResult(new ResponseWrapper<AshbyApplicationInfo>
            {
                Success = true,
                StatusCode = HttpStatusCode.OK,
                Model = new AshbyApplicationInfo
                {
                    Id = applicationId,
                    CandidateId = candidateId
                }
            });
        }

        public Task<ResponseWrapper<AshbySurveySubmitResponse>> SubmitSurvey(string applicationId, string candidateId, AshbySurveyPayload survey, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(survey);

            logger.LogInformation(
                "[Ashby DRY RUN] surveySubmission.create suppressed for applicationId={ApplicationId}, surveyFormDefinitionId={SurveyId}. SubmittedValues: {SubmittedValues}",
                applicationId, survey.SurveyFormDefinitionId, survey.SubmittedValuesJson);

            return Task.FromResult(new ResponseWrapper<AshbySurveySubmitResponse>
            {
                Success = true,
                StatusCode = HttpStatusCode.OK,
                Model = new AshbySurveySubmitResponse()
            });
        }
    }
}
