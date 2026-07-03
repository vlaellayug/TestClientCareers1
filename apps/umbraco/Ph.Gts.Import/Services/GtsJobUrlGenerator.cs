using Google.Cloud.Talent.V4;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Core;
using Ph.Gts.Api.Models;
using Ph.Import.Core.Services;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// The default URL generator for GTS job vacancies
    /// </summary>
    public sealed class GtsJobUrlGenerator : JobUrlGeneratorBase<Job>
    {
        public GtsJobUrlGenerator(IShortStringHelper shortStringHelper, IUmbracoContextFactory umbracoContextFactory, AppCaches appCaches, ILocalizationService localizationService, IOptions<Ph.Import.Core.ImportConfig> importConfigOptions) 
            : base(shortStringHelper, umbracoContextFactory, appCaches, localizationService, importConfigOptions)
        {
        }

        /// <summary>
        /// Generates a job URL for each available culture and sets the default URL (based on default language)
        /// </summary>
        /// <param name="job">The GTS job vacancy</param>
        /// <returns>An array of URLs with corresponding culture</returns>
        public override IJobUrl[] GenerateUrls(Job job)
        {
            if (string.IsNullOrEmpty(job.RequisitionId))
            {
                throw new InvalidOperationException("You need an RequisitionId value on the job to generate a URL for it");
            }

            if (string.IsNullOrEmpty(job.Title))
            {
                throw new InvalidOperationException("You need a Title value on the job to generate a URL for it");
            }

            var baseUrls = this.GetBaseUrls();

            var jobUrls = new List<IJobUrl>(baseUrls.Count); // need to generate a new list

            foreach (var baseUrl in baseUrls)
            {
                jobUrls.Add(new JobUrl()
                {
                    Url = string.Format("{0}{1}/{2}/", baseUrl.Url, this.shortStringHelper.CleanStringForUrlSegment(job.RequisitionId), this.shortStringHelper.CleanStringForUrlSegment(job.Title)),
                    Culture = baseUrl.Culture,
                    IsDefault = baseUrl.IsDefault
                });
            }

            return jobUrls.ToArray();
        }
    }
}
