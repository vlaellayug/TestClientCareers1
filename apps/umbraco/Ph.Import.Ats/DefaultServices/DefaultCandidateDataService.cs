using Ph.BasePackage.Models;
using Ph.BasePackage.Services;

namespace Ph.Import.Ats.DefaultServices
{
    /// <summary>
    /// Default implementation of the candidate service that does nothing
    /// </summary>
    public class DefaultCandidateDataService : ICandidateDataService
    {
        public bool SupportsCandidatesSearch => false;

        public Task<DataResponse<CandidateApplications>> GetCandidates(string? email, string? jobId)
        {
            throw new NotImplementedException();
        }
    }
}
