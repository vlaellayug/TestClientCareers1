using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Ph.Ats.Icims.Models;
using Ph.Ats.Icims.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;

namespace Ph.Ats.Icims.EasyApply
{
    /// <summary>
    /// Normalises iCIMS application behaviour into the generic provider contract.
    /// Stays thin: form rendering delegates to <see cref="IcimsApplicationFormBuilder"/>,
    /// submission delegates to <see cref="IcimsApplicationSubmissionMapper"/> +
    /// <see cref="IIcimsApplicationService"/>. Lookups and status are intentionally
    /// unsupported (see notes inline).
    /// </summary>
    public sealed class IcimsApplicationProviderAdapter : IApplicationProviderAdapter
    {
        private static readonly JsonSerializerOptions DiagnosticSerializerOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        private readonly IcimsApplicationFormBuilder formBuilder;
        private readonly IcimsApplicationSubmissionMapper submissionMapper;
        private readonly IIcimsApplicationService applicationService;
        private readonly ILogger<IcimsApplicationProviderAdapter> logger;

        public IcimsApplicationProviderAdapter(
            IcimsApplicationFormBuilder formBuilder,
            IcimsApplicationSubmissionMapper submissionMapper,
            IIcimsApplicationService applicationService,
            ILogger<IcimsApplicationProviderAdapter> logger)
        {
            this.formBuilder = formBuilder;
            this.submissionMapper = submissionMapper;
            this.applicationService = applicationService;
            this.logger = logger;
        }

        public ApplicationFormProvider Provider => ApplicationFormProvider.Icims;

        public Task<ApplicationFormResponse> GetFormAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct) =>
            formBuilder.BuildAsync(sourceData, content, options, ct);

        public Task<ApplicationLookupResponse> ResolveLookupAsync(string sourceKey, ApplicationLookupRequest request, string? languageCode, CancellationToken ct) =>
            // No live iCIMS lookups today. Listnode option sets are short and shipped inline
            // via IcimsExtraFieldDefinition.Options. Surface a clear NotSupportedException so
            // a future "we need a dynamic listnode" feature has an obvious extension point.
            throw new NotSupportedException($"Lookup source '{sourceKey}' is not supported by the iCIMS adapter.");

        public Task<ApplicationValidationResponse> ValidateAsync(string validatorKey, ApplicationValidationRequest request, string? languageCode, CancellationToken ct) =>
            throw new NotSupportedException("iCIMS server-side validators are not supported.");

        public Task<ApplicationStatusResponse> GetStatusAsync(string candidateId, string jobId, string? languageCode, CancellationToken ct) =>
            // iCIMS doesn't expose a stable per-candidate "has this candidate applied" endpoint
            // — the workflow POST returns an Already-Applied conflict, which we handle inside
            // SubmitAsync. statusEnabled stays false on the form features dict.
            throw new NotSupportedException("iCIMS status checks are not supported.");

        public async Task<ApplicationSubmitResponse> SubmitAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            try
            {
                var submission = submissionMapper.Map(request);

                var candidate = await ResolveOrCreateCandidateAsync(submission, ct);

                await applicationService.UploadResumeAsync(candidate.Id, submission.Resume!, ct);

                submission.Workflow.AssociatedProfile = candidate.Id;

                long workflowId;
                try
                {
                    workflowId = await applicationService.CreateWorkflowAsync(submission.Workflow, ct);
                }
                catch (IcimsAlreadyAppliedException ex)
                {
                    logger.LogInformation(ex, "iCIMS reports candidate {CandidateId} has already applied to job {JobId}.", candidate.Id, request.JobId);
                    return new ApplicationSubmitResponse
                    {
                        Success = true,
                        CandidateId = candidate.Id.ToString(CultureInfo.InvariantCulture),
                        Message = "An existing application was found for this role.",
                        NextAction = "alreadyApplied"
                    };
                }

                return new ApplicationSubmitResponse
                {
                    Success = true,
                    SubmissionId = workflowId.ToString(CultureInfo.InvariantCulture),
                    ApplicationId = workflowId.ToString(CultureInfo.InvariantCulture),
                    CandidateId = candidate.Id.ToString(CultureInfo.InvariantCulture),
                    Message = "Application submitted successfully.",
                    NextAction = "redirect"
                };
            }
            catch (ApplicationSubmissionException)
            {
                throw;
            }
            catch (IcimsApplicationServiceException ex)
            {
                logger.LogError(ex, "iCIMS rejected the application submission with upstream status {UpstreamStatus}.", ex.UpstreamStatus);
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.UpstreamSubmitFailed,
                    "The application could not be accepted by iCIMS.",
                    upstreamStatus: ex.UpstreamStatus,
                    innerException: ex);
            }
        }

        public async Task<ApplicationRawSubmitPayloadResponse> GenerateRawPayloadAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            var submission = submissionMapper.Map(request);

            // Surface the assembled payloads + a non-binary echo of the resume metadata
            // so the diagnostic preview tooling can inspect the outbound shape without
            // leaking the CV bytes into the response.
            var diagnostic = new
            {
                Person = submission.Person,
                Workflow = submission.Workflow,
                Resume = submission.Resume is null ? null : new
                {
                    submission.Resume.FileName,
                    submission.Resume.ContentType,
                    SizeBytes = submission.Resume.Bytes.LongLength
                },
                LookupEmail = submission.ExistingCandidateLookupEmail
            };

            var raw = JsonSerializer.Serialize(diagnostic, DiagnosticSerializerOptions);
            return await Task.FromResult(new ApplicationRawSubmitPayloadResponse
            {
                RawPayload = raw,
                ContentType = "application/json",
                Format = "json"
            });
        }

        private async Task<IcimsCandidateRef> ResolveOrCreateCandidateAsync(IcimsApplicationSubmission submission, CancellationToken ct)
        {
            var email = submission.ExistingCandidateLookupEmail;
            if (!string.IsNullOrWhiteSpace(email))
            {
                var existing = await applicationService.GetPersonByEmailAsync(email, ct);
                if (existing is not null)
                {
                    return existing;
                }
            }

            try
            {
                return await applicationService.CreatePersonAsync(submission.Person, ct);
            }
            catch (IcimsDuplicateEmailException ex) when (!string.IsNullOrWhiteSpace(email))
            {
                logger.LogInformation(ex, "iCIMS reported duplicate email '{Email}' on create; falling back to by-email lookup.", email);
                var resolved = await applicationService.GetPersonByEmailAsync(email, ct);
                if (resolved is not null)
                {
                    return resolved;
                }

                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.CandidateCreationFailed,
                    "iCIMS reported a duplicate email but the existing candidate could not be located.",
                    innerException: ex);
            }
        }
    }
}
