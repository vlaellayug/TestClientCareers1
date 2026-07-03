using Microsoft.Extensions.Logging;
using Ph.Ats.WorkdayDirect.Models;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using CandidateApplications = Ph.BasePackage.Models.CandidateApplications;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Workday implementation of <see cref="ICandidateDataService"/>. Looks a candidate up by email via the
    /// Workday recruiting SOAP API and returns their applications for the vacancies dashboard.
    /// </summary>
    public sealed class WorkdayCandidateDataService : ICandidateDataService
    {
        private readonly IWorkdayRecruitingService recruitingService;
        private readonly ILogger<WorkdayCandidateDataService> logger;

        public WorkdayCandidateDataService(IWorkdayRecruitingService recruitingService, ILogger<WorkdayCandidateDataService> logger)
        {
            this.recruitingService = recruitingService ?? throw new ArgumentNullException(nameof(recruitingService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public bool SupportsCandidatesSearch => true;

        /// <inheritdoc />
        public async Task<DataResponse<CandidateApplications>> GetCandidates(string? email, string? jobId)
        {
            var response = new DataResponse<CandidateApplications>();

            if (string.IsNullOrWhiteSpace(email))
            {
                response.Alerts.Add(new AlertModel(AlertType.Warning, "An email address is required to look up a candidate."));
                return response;
            }

            try
            {
                var applications = await recruitingService.GetCandidateApplicationsByEmailAsync(email);

                if (applications == null)
                {
                    response.Alerts.Add(new AlertModel(AlertType.Info, $"No candidate was found in Workday for '{email}'."));
                    return response;
                }

                var mapped = applications.ToBasicCandidateApplications(jobId);

                if (mapped.Applications?.Any() != true)
                {
                    var message = string.IsNullOrWhiteSpace(jobId)
                        ? $"The candidate '{email}' has no applications in Workday."
                        : $"The candidate '{email}' has no applications in Workday for job '{jobId}'.";
                    response.Alerts.Add(new AlertModel(AlertType.Info, message));
                }

                response.Data = [mapped];
                return response;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Workday: error retrieving candidate applications for {email} (job {jobId}).", email, jobId);
                response.Alerts.Add(new AlertModel(AlertType.Danger, $"Error retrieving candidate data from Workday for '{email}'.", exception: ex));
                return response;
            }
        }
    }
}
