using Ph.Jobs.Contracts;
using Ph.Modules;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Service for returning jobs that are related to another job
    /// </summary>
    public interface IRelatedJobsService
    {
        Task<IEnumerable<AzureJobResult>> GetRelatedJobsAsync(string id, int maxJobs = 3, string? culture = null, CancellationToken cancellationToken = default);

        Task<IEnumerable<AzureJobResult>> GetRelatedJobsAsync<T>(T job, int maxJobs = 3, string? culture = null, CancellationToken cancellationToken = default) where T : class;

        Task<IEnumerable<AzureJobResult>> GetRelatedJobsAsync(PersonalisationData personalisationData, int maxJobs = 3, string? culture = null, CancellationToken cancellationToken = default);
    }
}