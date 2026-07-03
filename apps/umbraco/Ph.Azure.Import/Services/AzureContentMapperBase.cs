using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// Base class for mapping content from job models to Azure Search content models of <see cref="AzureJob"/>
    /// Maps the common properties, inheritors should map specific properties
    /// </summary>
    /// <typeparam name="T">Azure Job</typeparam>
    /// <typeparam name="N">New Content</typeparam>
    public class AzureContentMapperBase<T, N> : IContentMapperService<AzureJob, N>
        where T : AzureJob
        where N : class, INewContent
    {
        protected readonly IUrlGenerator<AzureJob> urlGenerator;
        private readonly IValidIdentifierService validIdentifierService;

        public AzureContentMapperBase(IUrlGenerator<AzureJob> urlGenerator, IValidIdentifierService validIdentifierService)
        {
            this.urlGenerator = urlGenerator;
            this.validIdentifierService = validIdentifierService;
        }

        /// <summary>
        /// Updates the content from the passed job <see cref="N"/> model
        /// </summary>
        /// <param name="content">The azure job to update</param>
        /// <param name="job">The ATS job passed</param>
        /// <param name="alerts">Optional alerts</param>
        /// <returns></returns>
        public virtual Task UpdateContentWithAsync(AzureJob content, N job, List<AlertModel> alerts)
        {
            content.Id = this.validIdentifierService.EnsureValidIdentifier(job.Identifier); // ensure the id is valid for azure search and lowered for URLs
            content.OriginalId = job.Identifier; // this is the original id from the ATS system, unmodified
            content.Title = job.Title;

            content.Urls = urlGenerator.GenerateUrls(content).Cast<AzureJobUrl>().ToArray(); // generates job URLs based on the content

            // Azure Search can only sort by a single fixed field, so mirror the primary (first) location's
            // coordinate onto the sortable PrimaryLocationPoint. Done in the base so it applies to every job
            // regardless of whether the point came from the ATS or from geocoding.
            content.PrimaryLocationPoint = content.PrimaryLocation.LocationPoint;

            return Task.CompletedTask;
        }
    }
}
