using Microsoft.Extensions.Options;
using Ph.BasePackage.Core;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// The default URL generator for Azure job vacancies
    /// </summary>
    public sealed class AzureJobUrlGenerator : JobUrlGeneratorBase<AzureJob>
    {
        public AzureJobUrlGenerator(IShortStringHelper shortStringHelper, IUmbracoContextFactory umbracoContextFactory, AppCaches appCaches, ILocalizationService localizationService, IOptions<ImportConfig> importConfigOptions)
            : base(shortStringHelper, umbracoContextFactory, appCaches, localizationService, importConfigOptions)
        {
        }

        /// <summary>
        /// Generates a job URL for each available culture and sets the default URL (based on default language)
        /// </summary>
        /// <param name="jobVacancy">The job vacancy</param>
        /// <returns>An array of URLs with corresponding culture</returns>
        /// <remarks>
        /// Azure search needs arrays
        /// </remarks>
        public override IJobUrl[] GenerateUrls(AzureJob jobVacancy)
        {
            if (string.IsNullOrEmpty(jobVacancy.Id))
            {
                throw new InvalidOperationException("You need an Id value on the job to generate a URL for it");
            }

            if (string.IsNullOrEmpty(jobVacancy.Title))
            {
                throw new InvalidOperationException("You need a Title value on the job to generate a URL for it");
            }

            var baseUrls = this.GetBaseUrls();

            var jobUrls = new List<IJobUrl>(baseUrls.Count); // need to generate a new list

            foreach (var baseUrl in baseUrls)
            {
                jobUrls.Add(new AzureJobUrl()
                {
                    Url = string.Format("{0}{1}/{2}/", baseUrl.Url, this.shortStringHelper.CleanStringForUrlSegment(jobVacancy.Id), this.shortStringHelper.CleanStringForUrlSegment(jobVacancy.Title)),
                    Culture = baseUrl.Culture,
                    IsDefault = baseUrl.IsDefault
                });
            }

            return jobUrls.ToArray();
        }
    }
}
