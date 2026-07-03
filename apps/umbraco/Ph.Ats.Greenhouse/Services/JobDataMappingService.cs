using Microsoft.Extensions.Logging;
using Ph.Ats.Greenhouse.Models;
using Ph.Rest;

namespace Ph.Ats.Greenhouse.Services
{
    /// <summary>
    /// Service for mapping Job Board jobs with the Harvest API job post dates
    /// </summary>
    public sealed class JobDataMappingService
    {
        private readonly ILogger<JobDataService> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="JobDataMappingService"/> class
        /// </summary>
        public JobDataMappingService(ILogger<JobDataService> logger)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Maps all jobs between two seperate API responses to provide all required job data
        /// </summary>
        /// <returns>A collection of jobs</returns>
        public IEnumerable<GreenhouseJob> MapJobs(ResponseWrapper<JobListing> jobBoardResponse, ResponseWrapper<IEnumerable<JobDate>> harvestResponse)
        {
            if (jobBoardResponse.Model == null || !jobBoardResponse.Model.HasJobs)
            {
                logger.LogWarning("No jobs have been retrieved from the Greenhouse Jobs Board API response: {response}", jobBoardResponse.ToString());
                return [];
            }

            if (harvestResponse.Model == null || !harvestResponse.Model.Any())
            {
                logger.LogWarning("No data has been retrieved from the Harvest API response: {response}", jobBoardResponse.ToString());
                return [];
            }

            foreach (var job in jobBoardResponse.Model.Jobs)
            {
                var matchedPost = harvestResponse.Model.Where(x => x.IsExternalJob && x.Id == job.Id).FirstOrDefault();

                if (matchedPost != null)
                {
                    job.UpdatedDate = matchedPost.DisplayDate;
                }
                else
                {
                    job.UpdatedDate = DateTime.Now;
                    logger.LogWarning("Display date for the following job was not found, so the value has defaulted to the import date. Job Id: {id}", job.Id);
                }
            }

            return jobBoardResponse.Model.Jobs;
        }
    }
}
