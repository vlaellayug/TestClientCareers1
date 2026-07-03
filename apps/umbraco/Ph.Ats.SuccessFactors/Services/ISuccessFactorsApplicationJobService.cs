using Ph.Ats.SuccessFactors.Models;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Provides the SuccessFactors job data required by the generic application source layer.
    /// </summary>
    public interface ISuccessFactorsApplicationJobService
    {
        /// <summary>
        /// Gets a single requisition with the fields needed to build a generic application form.
        /// </summary>
        Task<ResponseWrapper<SapODataSingleResponse<JobRequisition>>> GetJobDetailAsync(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the screening questions for a requisition.
        /// </summary>
        Task<ResponseWrapper<JobScreeningResponse>> GetJobScreeningQuestions(string id, CancellationToken cancellationToken = default);
    }
}
