using Ph.Ats.Greenhouse.Models;
using Ph.Rest;

namespace Ph.Ats.Greenhouse.Services
{
    public interface IGreenhouseJobBoardService
    {
        Task<ResponseWrapper<DepartmentListing>> GetAllDepartments(CancellationToken cancellationToken = default);

        Task<ResponseWrapper<JobListing>> GetAllJobs(bool content = true, CancellationToken cancellationToken = default);

        Task<ResponseWrapper<OfficeListing>> GetAllLocations(CancellationToken cancellationToken = default);

        Task<ResponseWrapper<GreenhouseJob>> GetJobDetail(string id, bool includeQuestions = false, bool includePayTransparency = false, bool includeJson = false, CancellationToken cancellationToken = default);

        Task<string> GetJobJsonAsync(string id, bool includeQuestions, CancellationToken cancellationToken = default);

        Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default);

        Task<ResponseWrapper<ApplicationResponse>> SubmitApplication(string id, string json, CancellationToken cancellationToken = default);

        Task<ResponseWrapper<BoardDetails>> GetBoardDetails(CancellationToken cancellationToken = default);
    }
}