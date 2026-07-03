using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Used to manipulate the application URL for a job most frequently to add a culture to the URL
    /// </summary>
    /// <remarks>
    /// When application forms are enabled, returns the configured provider's application page URL with the job id appended; otherwise returns the job's ATS application URL.
    /// </remarks>
    public class DefaultApplicationUrlService : IApplicationUrlService
    {
        private readonly FeaturesConfig features;
        private readonly IJobBoardSiteService jobBoardSiteService;

        public DefaultApplicationUrlService(IOptions<FeaturesConfig> featuresConfig, IJobBoardSiteService jobBoardSiteService)
        {
            this.features = featuresConfig.Value;
            this.jobBoardSiteService = jobBoardSiteService;
        }

        public string? GetApplicationUrl(AzureJob job, string? culture, IQueryCollection? querystring = null)
        {
            if (!features.ApplicationsFormsEnabled)
            {
                return job.ApplicationUrl;
            }

            var applyPage = jobBoardSiteService.GetApplicationPage(features.ApplicationFormProvider);

            if (applyPage is null)
            {
                return job.ApplicationUrl;
            }

            var url = applyPage.Url(culture);

            return QueryHelpers.AddQueryString(url, "id", job.Id);
        }
    }
}
