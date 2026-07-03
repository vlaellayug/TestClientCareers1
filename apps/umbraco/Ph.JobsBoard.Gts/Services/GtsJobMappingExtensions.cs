using Google.Cloud.Talent.V4;
using Google.Protobuf.Collections;
using Ph.Gts.Api.Extensions;
using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Used to map GTS jobs to Azure equivalents so we don't need to modify underlying services
    /// </summary>
    public static class GtsToAzureJobMappingExtensions
    {
        /// <summary>
        /// Maps a GTS job search result to an Azure Job Result
        /// </summary>
        /// <param name="matchingJob">The GTS job</param>
        /// <returns>An Azure job result</returns>
        public static AzureJobResult ToAzureJobResult(this SearchJobsResponse.Types.MatchingJob matchingJob)
        {
            return matchingJob.Job.ToAzureJobResult();
        }

        /// <summary>
        /// Maps a GTS job to an Azure Job Result
        /// </summary>
        /// <param name="job">The GTS job</param>
        /// <returns>An Azure job result</returns>
        public static AzureJobResult ToAzureJobResult(this Job job)
        {
            var azJob = GetAzureJob(job);

            return azJob;
        }

        private static AzureJob GetAzureJob(Job job)
        {
            return new AzureJob()
            {
                Id = job.RequisitionId,
                Reference = job.RequisitionId,
                OriginalId = job.OriginalId() ?? job.RequisitionId,
                InternalName = job.Name,
                Title = job.Title,
                DisplayDate = job.PostingPublishTime != null ? job.PostingPublishTime.ToDateTime() : DateTime.MinValue,
                Teams = [new AzureJobTeam { Name = job.Department }],
                Locations = job.Addresses.ToAzureLocations(),
                Urls = job.Urls().Select(url => new AzureJobUrl(url)).ToArray()
            };
        }

        /// <summary>
        /// Converts to a full Azure Job
        /// </summary>
        /// <param name="job">The job</param>
        /// <returns></returns>
        public static AzureJob ToAzureJob(this Job job)
        {
            var azureJob = GetAzureJob(job);
            azureJob.Description = job.Description;
            azureJob.ApplicationUrl = job.ApplicationUrl();

            return azureJob;
        }

        /// <summary>
        /// Maps a collection of GTS job search result to a collection of Azure Job Results
        /// </summary>
        /// <param name="matchingJobs">The list of jobs</param>
        /// <returns>A list of Azure jobs</returns>
        public static IEnumerable<AzureJobResult> ToAzureJobResults(this RepeatedField<SearchJobsResponse.Types.MatchingJob> matchingJobs)
        {
            return matchingJobs.Select(j => j.ToAzureJobResult());
        }

        /// <summary>
        /// Maps a collection of GTS jobs to a collection of Azure Job Results
        /// </summary>
        /// <param name="jobs">The list of jobs</param>
        /// <returns>A list of Azure jobs</returns>
        public static IEnumerable<AzureJobResult> ToAzureJobResults(this IEnumerable<Job> jobs)
        {
            return jobs.Select(j => j.ToAzureJobResult());
        }

        /// <summary>
        /// Maps GTS addresses to Azure locations
        /// </summary>
        /// <param name="addresses">The addresses</param>
        /// <returns>A list of locations</returns>
        public static AzureJobLocation[] ToAzureLocations(this RepeatedField<string> addresses)
        {
            return addresses.Select(a => ParseJobLocationFromAddress(a)).ToArray();
        }

        private static AzureJobLocation ParseJobLocationFromAddress(string address)
        {
            var parts = address.Split(',', StringSplitOptions.TrimEntries);

            var len = parts.Length;

            var loc = new AzureJobLocation();

            if (len > 0)
            {
                loc.City = parts[0];
            }

            if (len > 1)
            {
                loc.Region = parts[1];
            }

            if (len > 2)
            {
                loc.Country = parts[2];
            }
            else
            {
                loc.Country = "United States";
            }

            if (len > 3)
            {
                loc.Address = parts[3];
            }

            if (len > 4)
            {
                loc.PostalCode = parts[4];
            }

            loc.Identifier = $"{loc.City}, {loc.Region}, {loc.PostalCode}";

            return loc;

        }
    }
}
