using Ph.Ats.Ashby.Models;
using Ph.Rest;

namespace Ph.Ats.Ashby.Services
{
    /// <summary>
    /// Service contract for fetching and processing Ashby job applications.
    /// Used by the Easy Apply flow.
    /// </summary>
    public interface IAshbyFormService
    {
        /// <summary>
        /// Gets the basic job properties together with the application form definition
        /// for a single Ashby job from <c>jobPosting.info</c>.
        /// </summary>
        Task<ResponseWrapper<AshbyJobForm>> GetJobForm(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Submits an application form to Ashby's <c>applicationForm.submit</c> endpoint as multipart/form-data.
        /// </summary>
        Task<ResponseWrapper<AshbySubmitResponse>> SubmitApplicationForm(AshbyApplicationFormPayload payload, CancellationToken cancellationToken = default);

        /// <summary>
        /// Resolves the canonical <c>applicationId</c> and <c>candidateId</c> from a
        /// <c>submittedFormInstanceId</c> via <c>application.info</c>.
        /// </summary>
        Task<ResponseWrapper<AshbyApplicationInfo>> GetApplicationInfo(string submittedFormInstanceId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Submits one survey form's answers via <c>surveySubmission.create</c>.
        /// Should be called after the application has been created and the candidate id is known.
        /// </summary>
        Task<ResponseWrapper<AshbySurveySubmitResponse>> SubmitSurvey(string applicationId, string candidateId, AshbySurveyPayload survey, CancellationToken cancellationToken = default);
    }
}
