using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Service for storing recently viewed jobs in Session state
    /// </summary>
    public abstract class RecentlyViewedJobServiceBase : IRecentlyViewedJobService
    {
        protected const string SessionKey = "PhCreative.RecentlyViewJobs";

        protected readonly ISession? session;
        private readonly IOptions<PersonalisationConfig> config;

        /// <summary>
        /// Instantiate the service with a reference to Session
        /// </summary>
        /// <param name="sessionManager">The session state manager</param>
        public RecentlyViewedJobServiceBase(ISessionManager sessionManager, IOptions<PersonalisationConfig> config)
        {
            session = sessionManager.Session;
            this.config = config;
        }

        /// <summary>
        /// Adds a job by Id to the recently viewed jobs list asynchronously
        /// </summary>
        /// <param name="id">The Id of the job to add</param>
        public virtual async Task AddJobByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (session == null)
            {
                return;
            }

            cancellationToken.ThrowIfCancellationRequested();

            var jobs = await session.GetObjectAsync(SessionKey, new List<string>(config.Value.MaxRecentlyViewedJobs), cancellationToken) ?? [];

            if (jobs.Contains(id))
            {
                return;
            }

            jobs.Add(id);
            jobs = jobs.TakeLast(config.Value.MaxRecentlyViewedJobs).ToList();

            await session.SetObjectAsync(SessionKey, jobs, cancellationToken);
        }

        /// <summary>
        /// Gets a list of recently viewed jobs asynchronously
        /// </summary>
        /// <returns>The list of jobs</returns>
        public abstract Task<IEnumerable<AzureJobResult>> GetJobsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Orders the list of jobs by the reverse order of the list of Ids!
        /// </summary>
        /// <param name="ids">The Ids to order by</param>
        /// <param name="jobs">The jobs</param>
        /// <returns>The list in reverse order</returns>
        protected static IEnumerable<AzureJobResult> ReverseOrder(IEnumerable<string>? ids, List<AzureJobResult> jobs)
        {
            if (jobs == null || ids == null)
            {
                return [];
            }

            if (jobs.Count == 1)
            {
                return jobs; // if only 1 no need to reverse!
            }

            ids = ids.Distinct().ToList(); // ids need to be distinct for a dictionary

            var jobsDict = jobs.ToDictionary(k => k.Id, v => v); // map Ids to jobs

            var results = new List<AzureJobResult>(jobs.Count);

            // Async search returns jobs in "random" order as get them async so we need to return it in the reverse order they were added based on the list of Ids...

            var reversedIds = ids.Reverse();

            foreach (var id in reversedIds)
            {
                if (jobsDict.TryGetValue(id, out var job))
                {
                    results.Add(job);
                }
            }

            return results;
        }
    }
}
