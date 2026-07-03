using Google.Cloud.Talent.V4;
using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Gts.Api.Extensions;
using Ph.Import.Core.Services;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// Base class for mapping content from job models to GTS content models of <see cref="Job"/>
    /// Maps the common properties, inheritors should map specific properties
    /// </summary>
    /// <typeparam name="T">GTS Job</typeparam>
    /// <typeparam name="N">New Content</typeparam>
    public class GtsContentMapperBase<T, N> : IContentMapperService<Job, N>
        where T : class
        where N : class, INewContent
    {
        private readonly IUrlGenerator<Job> urlGenerator;
        private readonly IValidIdentifierService validIdentifierService;

        public GtsContentMapperBase(IUrlGenerator<Job> urlGenerator, IValidIdentifierService validIdentifierService)
        {
            this.urlGenerator = urlGenerator;
            this.validIdentifierService = validIdentifierService;
        }

        public virtual Task UpdateContentWithAsync(Job content, N job, List<AlertModel> alerts)
        {
            content.RequisitionId = this.validIdentifierService.EnsureValidIdentifier(job.Identifier).ToLowerInvariant(); // lowered to work in URLs
            content.AddOrUpdateOriginalId(job.Identifier); // adds the original, unmodified ID
            content.Title = job.Title;

            var urls = urlGenerator.GenerateUrls(content); // generates the URLs based on the RequisitionId

            foreach (var url in urls)
            {
                content.AddOrUpdateUrl(url);
            }

            return Task.CompletedTask;
        }
    }
}
