using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Soap;
using Ph.Ats.WorkdayDirect.Soap.Models.Candidate.GetCandidatesResponse;
using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting;
using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetEvergreenRequisitionsResponse;
using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetJobPostingsResponse;
using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetJobRequisitionsResponse;
using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetQuestionnairesResponse;
using Ph.SignalR.Hubs;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Service for interacting with Workday Recruiting API.
    /// </summary>
    public sealed class RecruitingService : SoapServiceBase, IWorkdayRecruitingService
    {
        public RecruitingService(ISoapClient soapClient, ILogger<RecruitingService> logger, IOptions<WorkdayConfig> config, IImportHubClientService importHubClientService, IWebHostEnvironment webHostEnvironment)
            : base(soapClient, logger, config, importHubClientService, webHostEnvironment)
        {
        }

        /// <summary>
        /// Fetch all Workday requisitions
        /// </summary>
        public async Task<List<WorkdayJob>> GetAllRequisitionsAsync(int countPerPage = DefaultPageSize, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return await FetchPagedDataAsync<Get_Job_Requisitions_Response, WorkdayJob>(
                response => response.Response_Data.Job_Requisition.Select(j => j.ToWorkdayJob(usePostingLocation: config.Mapping.UsePostingLocation)).ToList(),
                response => response.Response_Data.Job_Requisition,
                response => response.Response_Results,
                ServiceType.Recruiting,
                "Get_Job_Requisitions_Request.xml",
                "requisitions",
                1,
                countPerPage,
                languageCode: languageCode,
                ct: cancellationToken
            );
        }

        /// <summary>
        /// Fetch Evergreen requisitions only (if enabled in config)
        /// </summary>
        public async Task<List<WorkdayJob>> GetEvergreenRequisitionsAsync(int countPerPage = DefaultPageSize, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            if (config.Mapping.IncludeEvergreenReqs == false)
            {
                logger.LogInformation("Evergreen requisitions are disabled in configuration, skipping fetch.");
                return [];
            }

            return await FetchPagedDataAsync<Get_Evergreen_Requisitions_Response, WorkdayJob>(
                response => response.Response_Data.AllEvergreen.ToStandard().Select(j => j.ToWorkdayJob(evergeen: true, usePostingLocation: config.Mapping.UsePostingLocation)).ToList(),
                response => response.Response_Data.AllEvergreen,
                response => response.Response_Results,
                ServiceType.Recruiting,
                "Get_Evergreen_Requisitions_Request.xml",
                "Evergreen requisitions",
                1,
                countPerPage,
                languageCode: languageCode,
                ct: cancellationToken
            );
        }

        /// <summary>
        /// Fetches all Workday job postings
        /// </summary>
        /// <param name="countPerPage">The number of items per page</param>
        /// <returns>A list of postings</returns>
        public async Task<List<WorkdayPosting>> GetAllJobPostingsAsync(int countPerPage = DefaultPageSize, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return await FetchPagedDataAsync<Get_Job_Postings_Response, WorkdayPosting>(
                response => response.Response_Data.Job_Posting.Select(j => j.ToWorkdayPosting()).ToList(),
                response => response.Response_Data.Job_Posting,
                response => response.Response_Results,
                ServiceType.Recruiting,
                "Get_Job_Postings_Request.xml",
                "job postings",
                1,
                countPerPage,
                additionalParameters: new Dictionary<string, string>
                {
                    { "Job_Posting_Site_ID", config.JobPostingSiteId }
                },
                languageCode: languageCode,
                ct: cancellationToken
            );
        }

        /// <summary>
        /// Fetches all Questionnaires from Workday.
        /// </summary>
        /// <param name="countPerPage">The number of items per page</param>
        /// <returns>A list of postings</returns>
        public async Task<Get_Questionnaires_Response> GetAllQuestionnairesAsync(int countPerPage = DefaultPageSize, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return await FetchPagedDataAsResponseAsync<Get_Questionnaires_Response>(
                ServiceType.Recruiting,
                "Get_Questionnaires_Request.xml",
                "questionnaires",
                1,
                countPerPage,
                languageCode: languageCode,
                ct: cancellationToken
            );
        }

        /// <summary>
        /// Gets a Workday job requisition by its reference ID.
        /// </summary>
        /// <param name="reference">The job reference eg. R-00015</param>
        /// <returns>A matching job req or null if not found</returns>
        /// <exception cref="ArgumentException">Thrown when no reference is supplied</exception>
        public async Task<WorkdayJob?> GetRequisitionByReferenceAsync(string reference, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reference))
            {
                throw new ArgumentException("Reference cannot be null or empty.", nameof(reference));
            }

            var result = await FetchPagedDataAsync<Get_Job_Requisitions_Response, WorkdayJob>(
                response => response.Response_Data.Job_Requisition.Select(j => j.ToWorkdayJob(usePostingLocation: config.Mapping.UsePostingLocation)).ToList(),
                response => response.Response_Data.Job_Requisition,
                response => response.Response_Results,
                ServiceType.Recruiting,
                "Get_Job_Requisition_By_Ref.xml",
                "requisition",
                1,
                countPerPage: 1,
                additionalParameters: new Dictionary<string, string>
                {
                    { "Job_Requisition_ID", reference }
                },
                languageCode: languageCode,
                ct: cancellationToken
            );

            return result.FirstOrDefault();
        }

        /// <summary>
        /// Gets an Evergeen Workday job requisition by its reference ID.
        /// </summary>
        /// <param name="reference">The job reference eg. E-00001</param>
        /// <returns>A matching job req or null if not found</returns>
        /// <exception cref="ArgumentException">Thrown when no reference is supplied</exception>
        public async Task<WorkdayJob?> GetEvergreenRequisitionByReferenceAsync(string reference, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reference))
            {
                throw new ArgumentException("Reference cannot be null or empty.", nameof(reference));
            }

            var result = await FetchPagedDataAsync<Get_Evergreen_Requisitions_Response, WorkdayJob>(
                response => response.Response_Data.AllEvergreen.ToStandard().Select(j => j.ToWorkdayJob(evergeen: true, usePostingLocation: config.Mapping.UsePostingLocation)).ToList(),
                response => response.Response_Data.AllEvergreen,
                response => response.Response_Results,
                ServiceType.Recruiting,
                "Get_Evergreen_Requisition_By_Ref.xml",
                "Evergeen requisition",
                1,
                countPerPage: 1,
                additionalParameters: new Dictionary<string, string>
                {
                    { "Job_Requisition_ID", reference }
                },
                languageCode: languageCode,
                ct: cancellationToken
            );

            return result.FirstOrDefault();
        }

        /// <summary>
        /// Used for connectivity check to Workday and to see if there are any requisitions
        /// </summary>
        public async Task<List<WorkdayJob>> GetRequisitionsCheckAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return await FetchPagedDataAsync<Get_Job_Requisitions_Response, WorkdayJob>(
                response => response.Response_Data.Job_Requisition.Select(j => j.ToWorkdayJob(usePostingLocation: config.Mapping.UsePostingLocation)).ToList(),
                response => response.Response_Data.Job_Requisition,
                response => response.Response_Results,
                ServiceType.Recruiting,
                "Get_Job_Requisitions_Request.xml",
                "requisitions",
                pageNumber: 1,
                countPerPage: 1,
                recurse: false,
                maxIterations: 1,
                languageCode: languageCode,
                ct: cancellationToken
            );
        }

        /// <summary>
        /// Retrieves the candidate applications associated with the specified candidate reference (this is the Workday candidate WID)
        /// </summary>
        /// <returns>A <see cref="CandidateApplications"/> object representing the candidate's applications</returns>
        /// <exception cref="ArgumentException">Thrown if <paramref name="candidateReference"/> is null, empty, or consists only of whitespace.</exception>
        public async Task<CandidateApplications?> GetCandidateApplicationsByCandidateAsync(string candidateReference, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            var candidate = await GetCandidateByReferenceAsync(candidateReference, languageCode, cancellationToken);
            return candidate?.ToCandidateApplications();
        }

        /// <summary>
        /// Retrieves the candidate details associated with the specified candidate reference (this is the Workday candidate WID)
        /// </summary>
        /// <param name="candidateReference">The candidate reference ID (Workday candidate WID).</param>
        /// <param name="languageCode">The language code for the request.</param>
        /// <param name="cancellationToken">A cancellation token for the async operation.</param>
        /// <returns>A <see cref="CandidateDetails"/> object representing the candidate's details.</returns>
        public async Task<CandidateDetails?> GetCandidateDetailsByCandidateAsync(string candidateReference, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            var candidate = await GetCandidateByReferenceAsync(candidateReference, languageCode, cancellationToken);
            return candidate?.ToCandidateDetails();
        }

        public async Task<CandidateDetails?> GetCandidateDetailsByEmailAsync(string emailAddress, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            var candidate = await GetCandidateByEmailAsync(emailAddress, languageCode, cancellationToken);
            return candidate?.ToCandidateDetails();
        }

        public async Task<CandidateApplications?> GetCandidateApplicationsByEmailAsync(string emailAddress, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            var candidate = await GetCandidateByEmailAsync(emailAddress, languageCode, cancellationToken);
            return candidate?.ToCandidateApplications();
        }

        private async Task<Candidate?> GetCandidateByEmailAsync(string emailAddress, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(emailAddress))
            {
                throw new ArgumentException("Email address cannot be null or empty.", nameof(emailAddress));
            }

            return await GetSingleCandidateAsync(
                requestTemplate: "Get_Candidates_By_Email_Request.xml",
                additionalParameters: new Dictionary<string, string>
                {
                    { "email", emailAddress }
                },
                description: "candidate by email",
                languageCode: languageCode,
                cancellationToken: cancellationToken
            );
        }

        private async Task<Candidate?> GetCandidateByReferenceAsync(string candidateReference, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(candidateReference))
            {
                throw new ArgumentException("Reference cannot be null or empty.", nameof(candidateReference));
            }

            return await GetSingleCandidateAsync(
                requestTemplate: "Get_Candidates_Request.xml",
                additionalParameters: new Dictionary<string, string>
                {
                    { "Candidate_ID", candidateReference }
                },
                description: "candidate by reference",
                languageCode: languageCode,
                cancellationToken: cancellationToken
            );
        }

        private async Task<Candidate?> GetSingleCandidateAsync(string requestTemplate, Dictionary<string, string> additionalParameters, string description, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            var result = await FetchPagedDataAsync<Get_Candidates_Response, Candidate>(
                response => response.Response_Data?.Candidate.ToList() ?? [],
                response => response.Response_Data?.Candidate!,
                response => response.Response_Results,
                ServiceType.Recruiting,
                requestTemplate,
                description,
                1,
                countPerPage: 1,
                additionalParameters: additionalParameters,
                languageCode: languageCode,
                ct: cancellationToken
            );

            return result.FirstOrDefault();
        }
    }
}
