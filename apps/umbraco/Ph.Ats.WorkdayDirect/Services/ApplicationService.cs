using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Helpers;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Soap;
using Ph.Ats.WorkdayDirect.Soap.Models;
using Ph.Ats.WorkdayDirect.Soap.Models.Apply;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// This is the service that handles the application (candidate) submission to Workday.
    /// </summary>
    public sealed class ApplicationService : IWorkdayApplicationService
    {
        private readonly WorkdayConfig config;
        private readonly IApplicationRequestCreator applicationRequestCreator;
        private readonly ISoapClient soapClient;
        private readonly IWorkdayRecruitingService recruitingService;
        private readonly ILogger<ApplicationService> logger;

        public ApplicationService(IOptions<WorkdayConfig> config, IApplicationRequestCreator applicationRequestCreator, ISoapClient soapClient, IWorkdayRecruitingService recruitingService, ILogger<ApplicationService> logger)
        {
            this.config = config.Value;
            this.applicationRequestCreator = applicationRequestCreator;
            this.soapClient = soapClient;
            this.recruitingService = recruitingService;
            this.logger = logger;
        }

        /// <summary>
        /// Submits a candidate application to Workday
        /// </summary>
        /// <param name="app">The application data that we have gotten from our application form as JSON and serialised to this model</param>
        /// <param name="languageCode">The language code to determine which Workday Client (Credentials) to use.</param>
        /// <returns>The response from Workday</returns>
        /// <exception cref="ArgumentNullException">Thrown if no data sent</exception>
        public async Task<SoapResponse<PutCandidateResponse>> SubmitApplicationAsync(CandidateApplicationData app, string? languageCode = null, CancellationToken ct = default)
        {
            if (app == null)
            {
                throw new ArgumentNullException(nameof(app), "Candidate application data cannot be null.");
            }

            ct.ThrowIfCancellationRequested();

            await ValidateCandidateReferenceAsync(app, languageCode, ct);

            // 1. Generate the XML (Passing languageCode ensures we lookup the correct localized Source/Stage references)
            var xml = await GenerateCandidateRequestXmlAsync(app, languageCode, ct);

            logger.LogInformation("Workday: Submitting application for {jobId} by {CandidateEmail} ({CandidateName}) [Lang: {Lang}]",
                app.JobId, app.Candidate.EmailAddress, $"{app.Candidate.FirstName} {app.Candidate.LastName}", languageCode ?? "Default");

            // 2. Submit via SOAP (Passing languageCode ensures we use the correct OAuth token)
            var response = await this.soapClient.MakeRequestAsync<PutCandidateResponse>(
                ServiceType.Recruiting,
                xmlRequest: xml,
                languageCode: languageCode,
                ct: ct);

            if (response.Success)
            {
                var candidateRef = response.Data.Candidate_Reference.ID;
                var applicationRef = response.Data.Candidate_Job_Application_Data.Job_Application_Reference.ID;

                logger.LogInformation("Workday: Application submitted successfully for {jobId} by {CandidateEmail}. Candidate Ref: {CandidateRef}, Application Ref: {ApplicationRef}",
                    app.JobId, app.Candidate.EmailAddress, candidateRef, applicationRef);
            }
            else
            {
                logger.LogError("Workday: Error submitting application for {jobId} by {CandidateEmail}. Error: {ErrorMessage}", app.JobId, app.Candidate.EmailAddress, response.Error);
            }

            return response;
        }

        private async Task ValidateCandidateReferenceAsync(CandidateApplicationData app, string? languageCode, CancellationToken ct)
        {
            var candidateId = app.Candidate.CandidateId?.Trim();

            if (string.IsNullOrWhiteSpace(candidateId))
            {
                return;
            }

            if (!ValidationHelper.LooksLikeWorkdayWid(candidateId))
            {
                logger.LogDebug("Workday: Ignoring candidate ID {CandidateId} for {CandidateEmail} because it is not a valid WID format.", candidateId, app.Candidate.EmailAddress);
                app.Candidate.CandidateId = null;
                return;
            }

            app.Candidate.CandidateId = candidateId;

            try
            {
                var candidate = await recruitingService.GetCandidateDetailsByCandidateAsync(candidateId, languageCode, ct);

                if (candidate == null)
                {
                    logger.LogInformation("Workday: Candidate ID {CandidateId} for {CandidateEmail} was not found. Submitting as a new candidate instead.", candidateId, app.Candidate.EmailAddress);

                    app.Candidate.CandidateId = null;
                    return;
                }

                logger.LogDebug("Workday: Validated candidate ID {CandidateId} for {CandidateEmail} before submission.", candidateId, app.Candidate.EmailAddress);
            }
            catch (Exception ex) when (IsInvalidCandidateReference(ex))
            {
                logger.LogWarning(ex, "Workday: Candidate ID {CandidateId} for {CandidateEmail} is no longer valid. Submitting as a new candidate instead.", candidateId, app.Candidate.EmailAddress);
                app.Candidate.CandidateId = null;
            }
        }

        private static bool IsInvalidCandidateReference(Exception ex)
        {
            if (ex is not InvalidOperationException)
            {
                return false;
            }

            return ex.Message.Contains("SerializationIdNotFoundException", StringComparison.OrdinalIgnoreCase)
                || (ex.Message.Contains("Invalid ID value", StringComparison.OrdinalIgnoreCase)
                    && ex.Message.Contains("type = 'WID'", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Gets the SOAP XML request generated from the candidate application data.
        /// </summary>
        /// <param name="candidateApplicationData">The application data</param>
        /// <param name="languageCode">The language context</param>
        /// <returns>An XML string</returns>
        public async Task<string> GenerateCandidateRequestXmlAsync(CandidateApplicationData candidateApplicationData, string? languageCode = null, CancellationToken ct = default)
        {
            if (candidateApplicationData.ScreeningQuestionnaires != null && candidateApplicationData.ScreeningQuestionnaires.Count > 0)
            {
                // remove any questionnaires that have no answers
                candidateApplicationData.ScreeningQuestionnaires = candidateApplicationData.ScreeningQuestionnaires.Where(q => q.Answers != null && q.Answers.Count > 0).ToList();
            }

            // Pass languageCode so the creator can look up localized default stages/sources
            var envelope = await this.applicationRequestCreator.GenerateSoapRequestAsync(candidateApplicationData, languageCode, ct);

            var xml = this.applicationRequestCreator.SerializeSoapEnvelopeAsXml(envelope);

            return xml;
        }

        /// <summary>
        /// Determines whether a candidate has applied for a specific job requisition.
        /// </summary>
        /// <remarks>This method checks the candidate's application history to determine if they have applied for the specified job requisition.
        /// </remarks>
        /// <param name="candidateReference">The unique reference identifier WID for the candidate eg. 48a3d5902e7d9011d36f0023e4860000</param>
        /// <param name="jobRequisitionId">The unique identifier for the job requisition eg. R-00015</param>
        /// <param name="languageCode">The language context</param>
        /// <returns>
        /// <see langword="true"/> if the candidate has applied for the specified job requisition; otherwise, <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentException">Thrown if <paramref name="candidateReference"/> is null, empty, or consists only of whitespace. -or- Thrown
        /// if <paramref name="jobRequisitionId"/> is null, empty, or consists only of whitespace.</exception>
        public async Task<CandidateApplicationStatus> CheckIfCandidateHasAppliedForJob(string candidateReference, string jobRequisitionId, string? languageCode = null, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(candidateReference))
            {
                throw new ArgumentException("Candidate reference cannot be null or empty - it should be a WID.", nameof(candidateReference));
            }

            if (string.IsNullOrWhiteSpace(jobRequisitionId))
            {
                throw new ArgumentException("Job requisition ID cannot be null or empty - it should be a job req ID.", nameof(jobRequisitionId));
            }

            ct.ThrowIfCancellationRequested();

            // Pass languageCode to ensure we query the correct client/tenant context if that matters for data visibility
            var response = await recruitingService.GetCandidateApplicationsByCandidateAsync(candidateReference, languageCode, ct);

            if (response == null)
            {
                return CandidateApplicationStatus.NotAppliedStatus;
            }

            var application = response.JobsAppliedTo.FirstOrDefault(job => job.JobRequisitionId.Equals(jobRequisitionId, StringComparison.OrdinalIgnoreCase));

            if (application == null)
            {
                return CandidateApplicationStatus.NotAppliedStatus;
            }

            return new CandidateApplicationStatus
            {
                HasApplied = true,
                Application = application
            };
        }
    }
}
