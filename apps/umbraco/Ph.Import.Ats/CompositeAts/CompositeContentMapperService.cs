using Ph.Azure.Import.Services;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.CompositeAts
{
    /// <summary>
    /// Maps content from job models (fetched from all the different ATS systems) to Azure Search content models of <see cref="AzureJob"/>
    /// </summary>
    public sealed class CompositeContentMapperService : AzureContentMapperBase<AzureJob, CompositeImportModel>
    {
        private readonly IHtmlCleaner htmlCleaner;

        public CompositeContentMapperService(IUrlGenerator<AzureJob> urlGenerator, IValidIdentifierService validIdentifierService, IHtmlCleaner htmlCleaner) 
            : base(urlGenerator, validIdentifierService)
        {
            this.htmlCleaner = htmlCleaner;
        }

        /// <summary>
        /// Updates the content from the passed <see cref="CompositeImportModel"/> model
        /// </summary>
        /// <param name="job">The job data</param>
        /// <param name="content">The content to update</param>
        /// <param name="alerts">Any alert messages you wish to add to</param>
        public override Task UpdateContentWithAsync(AzureJob content, CompositeImportModel job, List<AlertModel> alerts)
        {
            if (job == null)
            {
                throw new ArgumentNullException(nameof(job), "The job vacancy you passed is null");
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content), "The job content you are attempting to update is null");
            }

            string cleanedDescription = htmlCleaner.CleanHtml(job.Description);

            content.Title = job.Title;
            content.DisplayDate = job.DisplayDate ?? DateTime.Now;

            content.Description = cleanedDescription;

            content.Teams = job.Teams.Select(t => new AzureJobTeam { Name = t }).ToArray();
            content.ContractType = job.ContractType;

            if (job.Locations != null)
            {
                content.Locations = job.Locations.ToArray();

            }
            else
            {
                content.Locations = [];
            }

            content.ApplicationUrl = job.ApplicationUrl;
            content.Remote = job.Remote;
            content.WorkPattern = job.WorkType;

            content.AdditionalText = $"{string.Join(", ", content.Teams.Select(t => t.Name))} {content.WorkPattern} "; // this is for any other additional searchable text

            if (content.Locations.Length != 0)
            {
                var location = content.Locations.First();
                content.AdditionalText += $", {location.City}, {location.Region}, {location.Country}";
            }

            // Remember to call base class to generate Ids and URLs

            base.UpdateContentWithAsync(content, job, alerts);

            return Task.CompletedTask;
        }
    }
}
