using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.HttpRest;
using Ph.Ats.SuccessFactors.Models;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Rest;
using Ph.SignalR.Hubs;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Used to process job applications in SuccessFactors.
    /// </summary>
    /// <remarks>
    /// See https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/jobapplication?locale=en-US&q=picklist
    /// </remarks>
    public class ApplicationService : SapRestServiceBase, ISapApplicationService, IApplicationsService
    {
        public const string ApplicationEndpoint = "JobApplication";
        private readonly ISapCandidateService candidateService;

        public ApplicationService(SuccessFactorsRestClient restClient, IOptions<SuccessFactorsConfig> config, ISapCandidateService candidateService, IImportHubClientService hubClientService, ILogger<ApplicationService> logger)
            : base(restClient, config, hubClientService, logger)
        {
            this.candidateService = candidateService;
        }

        /// <summary>
        /// Orchestrates an application from a front-end request: finds/creates the candidate, 
        /// maps the payload, and submits to SAP.
        /// </summary>
        public async Task<ResponseWrapper<SapODataSingleResponse<ApplicationCreateResult>, SapODataErrorResponse>> CreateJobApplicationAsync(JobApplicationRequest request, CancellationToken cancellationToken = default)
        {
            var applicationToSubmit = await BuildJobApplicationAsync(request, cancellationToken);

            // Delegate to the primitive method
            var applicationResponse = await CreateJobApplicationAsync(applicationToSubmit, cancellationToken);

            return applicationResponse;
        }

        public Task<string> GenerateRawJobApplicationPayloadAsync(JobApplicationRequest request, CancellationToken cancellationToken = default)
        {
            // Use a placeholder candidate ID — no SAP API calls should be made for a raw payload preview.
            var application = ApplicationMapper.ToSapJobApplication(request, "MOCK-CANDIDATE-ID");
            application.Source ??= config.Defaults.ApplicationSource;
            if (application.CandidateSource is null && config.Defaults.CandidateSourceId.HasValue)
                application.CandidateSource = SapRef.FromId(config.Defaults.CandidateSourceId.Value.ToString());
            return Task.FromResult(JsonSerializer.Serialize(application, debugJsonOptions));
        }

        /// <summary>
        /// Used to create a job application in SuccessFactors.
        /// </summary>
        /// <param name="application"></param>
        /// <param name="cancellationToken"></param>
        /// <returns>A response containing the data</returns>
        /// <exception cref="InvalidOperationException"></exception>
        /// <remarks>
        /// This first checks if there is a candidate that matches the provided information and, if not, creates ones.
        /// The candidate is then linked to the job application before creating it in SuccessFactors.
        /// </remarks>
        public virtual async Task<ResponseWrapper<SapODataSingleResponse<ApplicationCreateResult>, SapODataErrorResponse>> CreateJobApplicationAsync(JobApplicationCreate application, CancellationToken cancellationToken = default)
        {
            // Apply defaults
            application.Source ??= config.Defaults.ApplicationSource;

            if (application.CandidateSource is null && config.Defaults.CandidateSourceId.HasValue)
            {
                application.CandidateSource = SapRef.FromId(config.Defaults.CandidateSourceId.Value.ToString());
            }

            // 2. Debug Inspection Block
#if DEBUG
            // You can set a breakpoint on 'debugJson' to inspect the exact application creation payload
            string debugJson = JsonSerializer.Serialize(application, debugJsonOptions);

            // Log it so you can see it in the Output window/Console
            Console.WriteLine("Creating application...");
            Console.WriteLine(debugJson);
#endif

            return await restClient.Post<SapODataSingleResponse<ApplicationCreateResult>, SapODataErrorResponse>(ApplicationEndpoint, application, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Checks whether a candidate already has a job application for the specified requisition.
        /// </summary>
        public async Task<ExistingApplicationCheckResult> CheckCandidateHasAppliedAsync(string candidateId, string jobId, string? locale = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(candidateId))
            {
                throw new ArgumentException("Candidate ID is required.", nameof(candidateId));
            }

            if (string.IsNullOrWhiteSpace(jobId))
            {
                throw new ArgumentException("Job ID is required.", nameof(jobId));
            }

            var query = BuildExistingApplicationQuery(candidateId, jobId);
            var existingApplication = await GetExistingApplicationMatchAsync(query, cancellationToken);

            if (existingApplication is null)
            {
                return new ExistingApplicationCheckResult
                {
                    HasApplied = false
                };
            }

            return new ExistingApplicationCheckResult
            {
                HasApplied = true,
                ApplicationId = existingApplication.ApplicationId,
                CandidateId = existingApplication.CandidateId,
                JobReqId = existingApplication.JobReqId,
                Status = existingApplication.Status,
                AppStatusSetItemId = existingApplication.AppStatusSetItemId
            };
        }

        public bool SupportsApplicationsList => true;

        /// <summary>
        /// Used to list applications in the Vacancies dashboard
        /// </summary>
        public async Task<DataResponse<JobApplication>> GetDashboardApplications(int max, string? applicationId, string? jobId, CancellationToken ct = default)
        {
            var query = new Dictionary<string, StringValues>
            {
                ["$expand"] = "candidate,jobRequisition,jobRequisition/jobReqLocale",
                ["$select"] = "applicationId,lastModifiedDateTime,jobRequisition/jobReqId,jobRequisition/jobReqLocale/jobTitle,candidate/candidateId,candidate/firstName,candidate/lastName,candidate/contactEmail,candidate/primaryEmail",
                ["$orderby"] = "lastModifiedDateTime desc",
                ["$top"] = max.ToString()
            };

            var filter = BuildJobApplicationFilter(jobId, applicationId);
            if (!string.IsNullOrEmpty(filter))
            {
                query["$filter"] = filter;
            }

            var resp = await GetPageAsync<SapODataResponse<JobApplicationSummary>>(endpoint: ApplicationEndpoint, query: query, skiptoken: null, cancellationToken: ct);

            DataResponse<JobApplication> applicationsResponse = new()
            {
                Data = []
            };


            if (resp.Success && resp.HasModel)
            {
                var results = resp.Model.Data.Results;

                foreach (var item in results)
                {
                    var application = new JobApplication
                    {
                        Id = item.ApplicationId,
                        ChangedDate = item.LastModifiedDateTime,
                        UpdatedDate = item.LastModifiedDateTime,
                        CreateDate = item.LastModifiedDateTime,
                        Job = new BasicJob
                        {
                            Id = item.JobRequisition?.JobReqId ?? string.Empty,
                            Title = item.JobRequisition?.JobReqLocale?.Results?.FirstOrDefault()?.JobTitle ?? string.Empty
                        },
                        Candidate = new BasicCandidate
                        {
                            Id = item.Candidate?.CandidateId ?? string.Empty,
                            FirstName = item.Candidate?.FirstName ?? string.Empty,
                            LastName = item.Candidate?.LastName ?? string.Empty,
                            Email = item.Candidate?.PrimaryEmail ?? item.Candidate?.ContactEmail ?? string.Empty
                        }
                    };
                    applicationsResponse.Data.Add(application);
                }
            }
            else
            {
                applicationsResponse.Alerts.Add(new AlertModel
                {
                    AlertType = AlertType.Danger,
                    Message = resp.ErrorMessage ?? "Failed to retrieve job applications.",
                });
            }

            return applicationsResponse;
        }

        private static string BuildJobApplicationFilter(string? jobReqId, string? applicationId)
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(jobReqId))
                parts.Add($"jobRequisition/jobReqId eq '{jobReqId.Replace("'", "''")}'");

            if (!string.IsNullOrWhiteSpace(applicationId))
                parts.Add($"applicationId eq '{applicationId.Replace("'", "''")}'");

            return parts.Count switch
            {
                0 => string.Empty,
                1 => parts[0],
                _ => $"({string.Join(" and ", parts)})" // or "or" depending on behavior
            };
        }

        protected virtual Task<ExistingJobApplicationMatch?> GetExistingApplicationMatchAsync(Dictionary<string, StringValues> query, CancellationToken cancellationToken = default)
            => GetSingleAsync<ExistingJobApplicationMatch>(ApplicationEndpoint, query, cancellationToken);

        private async Task<JobApplicationCreate> BuildJobApplicationAsync(JobApplicationRequest request, CancellationToken cancellationToken)
        {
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

            return ApplicationMapper.ToSapJobApplication(request, candidateResult.CandidateId);
        }

        private static Dictionary<string, StringValues> BuildExistingApplicationQuery(string candidateId, string jobId)
        {
            var trimmedCandidateId = candidateId.Trim();
            var trimmedJobId = jobId.Trim();

            return new Dictionary<string, StringValues>
            {
                ["$select"] = "applicationId,candidateId,jobReqId,status,appStatusSetItemId",
                ["$filter"] = $"candidateId eq '{EscapeODataString(trimmedCandidateId)}' and jobReqId eq '{EscapeODataString(trimmedJobId)}'",
                ["$top"] = "1"
            };
        }
    }
}
