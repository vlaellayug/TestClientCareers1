using Ph.BasePackage.Extensions;
using Ph.JobAlerts.Models;
using Ph.Jobs.Contracts;

namespace Ph.JobAlerts.Extensions
{
    public static class JobMappingExtensions
    {
        /// <summary>
        /// Converts a job model to a simplified model used when sending alerts
        /// </summary>
        /// <param name="job">The original job</param>
        /// <param name="culture">The culture</param>
        /// <param name="baseUrl">The base URL of the site to make the URL absolute</param>
        /// <returns>A simplified job model</returns>
        public static SimpleJob ToSimpleJob(this AzureJobResult job, Uri baseUrl, string? culture = null)
        {
            return new SimpleJob()
            {
                Title = job.Title,
                Url = baseUrl.Combine(job.Url(culture)),
                Location = job.LocationDisplay
            };
        }
    }
}
