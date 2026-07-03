using Ph.Ats.SuccessFactors.Models;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Gets the complete job vacancy data by combing requisitions with data from picklists
    /// </summary>
    public class VacancyService
    {
        private readonly JobService jobService;
        private readonly PickListService pickListService;

        public VacancyService(JobService jobService, PickListService pickListService)
        {
            this.jobService = jobService;
            this.pickListService = pickListService;
        }

        /// <summary>
        /// Gets all jobs and augments the data with values from any lookup lists
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public async Task<List<JobRequisition>> GetAllJobsAsync(CancellationToken cancellationToken = default)
        {
            // get jobs
            var jobsTask = jobService.GetAllJobsAsync(cancellationToken);

            // get lookups
            var employmentTypeLookupTask = pickListService.GetAllListOptionsLookupForLocaleAsync("employType", DefaultValues.Locale, cancellationToken: cancellationToken);
            var jobFunctionLookupTask = pickListService.GetAllListOptionsLookupForLocaleAsync("jobFunction", DefaultValues.Locale, cancellationToken: cancellationToken);

            await Task.WhenAll(jobsTask, employmentTypeLookupTask, jobFunctionLookupTask);

            var jobs = await jobsTask;
            var employmentTypeLookup = await employmentTypeLookupTask;
            var jobFunctionLookup = await jobFunctionLookupTask;

            cancellationToken.ThrowIfCancellationRequested();

            // asign values from lookups

            foreach (var job in jobs)
            {
                job.EmploymentType = GetLookupLabel(job.Filter3, employmentTypeLookup);
                job.JobFunction = GetLookupLabel(job.Filter2, jobFunctionLookup);
            }

            return jobs;
        }

        /// <summary>
        /// Used to fetch the label from a picklist via ID
        /// </summary>
        private static string? GetLookupLabel(SapListWrapper<PicklistOption>? filter, Dictionary<string, string> lookup)
        {
            if (filter?.HasResults != true)
            {
                return null;
            }

            var id = filter.GetFilterValue(PicklistValueType.Id);

            return !string.IsNullOrWhiteSpace(id) && lookup.TryGetValue(id, out var label)
                ? label
                : null;
        }
    }
}
