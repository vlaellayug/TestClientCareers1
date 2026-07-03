using System.Text.Json;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.Models;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Mock implementation of the application service for testing purposes.
    /// </summary>
    public class MockApplicationService : ISapApplicationService
    {
        private readonly ISapCandidateService candidateService;
        private readonly SuccessFactorsConfig config;
        private readonly List<ExistingJobApplicationMatch> createdApplications = [];
        private int nextApplicationId = 6500;
        private static readonly JsonSerializerOptions IndentedSerialisationOptions = new() { WriteIndented = true };

        public MockApplicationService(ISapCandidateService candidateService, IOptions<SuccessFactorsConfig> config)
        {
            this.candidateService = candidateService;
            this.config = config.Value;
        }

        /// <summary>
        /// Orchestrator: Maps the front-end request, interacts with the mock candidate service, and passes the result down.
        /// </summary>
        public async Task<ResponseWrapper<SapODataSingleResponse<ApplicationCreateResult>, SapODataErrorResponse>> CreateJobApplicationAsync(JobApplicationRequest request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(request.ContactEmail))
            {
                throw new ArgumentException("Primary email is required.");
            }

            if (string.IsNullOrEmpty(request.CountryCode))
            {
                throw new ArgumentException("Country code is required.");
            }

            var candidateCreate = request.ToSapCandidate();

            // Call the mock or real candidate service, depending on what is registered
            var candidateResolution = await candidateService.ResolveCandidateAsync(candidateCreate, request.CandidateId, cancellationToken);
            var candidateResult = candidateResolution.Candidate;

            if (candidateResult is null || string.IsNullOrEmpty(candidateResult.CandidateId))
            {
                throw new CandidateCreationException($"SAP returned a success response, but the candidate ID was missing for job application {request.JobReqId}");
            }

            if (candidateResolution.ReusedExistingCandidate && candidateResolution.EligibleForDuplicateCheck)
            {
                var existingApplication = await CheckCandidateHasAppliedAsync(candidateResult.CandidateId, request.JobReqId, cancellationToken: cancellationToken);
                if (existingApplication.HasApplied)
                {
                    throw new AlreadyAppliedException(
                        $"Candidate {candidateResult.CandidateId} has already applied for job {request.JobReqId}.",
                        existingApplication);
                }
            }

            // Map using the guaranteed candidate ID
            var applicationToSubmit = ApplicationMapper.ToSapJobApplication(request, candidateResult.CandidateId);

            // Pass to the primitive mock method below
            var applicationResult = await CreateJobApplicationAsync(applicationToSubmit, cancellationToken);

            return applicationResult;
        }

        /// <summary>
        /// Primitive: Applies defaults and returns a fake successful response without making HTTP calls.
        /// </summary>
        public Task<ResponseWrapper<SapODataSingleResponse<ApplicationCreateResult>, SapODataErrorResponse>> CreateJobApplicationAsync(JobApplicationCreate application, CancellationToken cancellationToken = default)
        {
            application.Source ??= config.Defaults.ApplicationSource;

            if (application.CandidateSource is null && config.Defaults.CandidateSourceId.HasValue)
            {
                application.CandidateSource = SapRef.FromId(config.Defaults.CandidateSourceId.Value.ToString());
            }

            // Just to simulate serialization behaviour if needed for testing logs
#pragma warning disable IDE0059 // Unnecessary assignment of a value
            var debugJson = JsonSerializer.Serialize(application, IndentedSerialisationOptions);
#pragma warning restore IDE0059 // Unnecessary assignment of a value

            var applicationId = Interlocked.Increment(ref nextApplicationId).ToString();

            ApplicationCreateResult result = new()
            {
                FirstName = application.FirstName,
                LastName = application.LastName,
                JobReqId = application.JobReqId,
                CandidateId = application.CandidateId,
                CellPhone = application.CellPhone,
                CountryCode = application.CountryCode,
                ContactEmail = application.ContactEmail,
                ApplicationId = applicationId
            };

            createdApplications.Add(new ExistingJobApplicationMatch
            {
                ApplicationId = applicationId,
                CandidateId = application.CandidateId,
                JobReqId = application.JobReqId,
                Status = "Open",
                AppStatusSetItemId = null
            });

            ResponseWrapper<SapODataSingleResponse<ApplicationCreateResult>, SapODataErrorResponse> applicationResponse = new()
            {
                Model = new SapODataSingleResponse<ApplicationCreateResult> { Data = result },
                Success = true,
                StatusCode = System.Net.HttpStatusCode.Created
            };

            // Using Task.FromResult since this specific overload doesn't need to await anything internally
            return Task.FromResult(applicationResponse);
        }

        public Task<string> GenerateRawJobApplicationPayloadAsync(JobApplicationRequest request, CancellationToken cancellationToken = default)
        {
            // Use a placeholder candidate ID — no API calls for a raw payload preview.
            var application = ApplicationMapper.ToSapJobApplication(request, "MOCK-CANDIDATE-ID");
            application.Source ??= config.Defaults.ApplicationSource;
            if (application.CandidateSource is null && config.Defaults.CandidateSourceId.HasValue)
                application.CandidateSource = SapRef.FromId(config.Defaults.CandidateSourceId.Value.ToString());
            return Task.FromResult(JsonSerializer.Serialize(application, IndentedSerialisationOptions));
        }

        public Task<ExistingApplicationCheckResult> CheckCandidateHasAppliedAsync(string candidateId, string jobId, string? locale = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(candidateId))
            {
                throw new ArgumentException("Candidate ID is required.", nameof(candidateId));
            }

            if (string.IsNullOrWhiteSpace(jobId))
            {
                throw new ArgumentException("Job ID is required.", nameof(jobId));
            }

            var match = createdApplications.FirstOrDefault(x =>
                string.Equals(x.CandidateId, candidateId.Trim(), StringComparison.OrdinalIgnoreCase)
                && string.Equals(x.JobReqId, jobId.Trim(), StringComparison.OrdinalIgnoreCase));

            ExistingApplicationCheckResult result = match is null
                ? new ExistingApplicationCheckResult { HasApplied = false }
                : new ExistingApplicationCheckResult
                {
                    HasApplied = true,
                    ApplicationId = match.ApplicationId,
                    CandidateId = match.CandidateId,
                    JobReqId = match.JobReqId,
                    Status = match.Status,
                    AppStatusSetItemId = match.AppStatusSetItemId
                };

            return Task.FromResult(result);
        }

        private async Task<JobApplicationCreate> BuildJobApplicationAsync(JobApplicationRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(request.ContactEmail))
            {
                throw new ArgumentException("Primary email is required.");
            }

            if (string.IsNullOrEmpty(request.CountryCode))
            {
                throw new ArgumentException("Country code is required.");
            }

            var candidateCreate = request.ToSapCandidate();

            var candidateResolution = await candidateService.ResolveCandidateAsync(candidateCreate, request.CandidateId, cancellationToken);
            var candidateResult = candidateResolution.Candidate;

            if (candidateResult is null || string.IsNullOrEmpty(candidateResult.CandidateId))
            {
                throw new CandidateCreationException($"SAP returned a success response, but the candidate ID was missing for job application {request.JobReqId}");
            }

            if (candidateResolution.ReusedExistingCandidate && candidateResolution.EligibleForDuplicateCheck)
            {
                var existingApplication = await CheckCandidateHasAppliedAsync(candidateResult.CandidateId, request.JobReqId, cancellationToken: cancellationToken);
                if (existingApplication.HasApplied)
                {
                    throw new AlreadyAppliedException(
                        $"Candidate {candidateResult.CandidateId} has already applied for job {request.JobReqId}.",
                        existingApplication);
                }
            }

            var applicationToSubmit = ApplicationMapper.ToSapJobApplication(request, candidateResult.CandidateId);
            applicationToSubmit.Source ??= config.Defaults.ApplicationSource;

            if (applicationToSubmit.CandidateSource is null && config.Defaults.CandidateSourceId.HasValue)
            {
                applicationToSubmit.CandidateSource = SapRef.FromId(config.Defaults.CandidateSourceId.Value.ToString());
            }

            return applicationToSubmit;
        }
    }
}
