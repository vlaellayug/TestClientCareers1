using Ph.Ats.Workday.Models;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.Workday
{
    /// <summary>
    /// Maps content from job models (fetched from Workday) to Azure Search content models of <see cref="AzureJob"/>
    /// </summary>
    public sealed class WorkdayContentMapperService : AzureContentMapperBase<AzureJob, WorkdayImportModel>
    {
        private readonly IHtmlCleaner htmlCleaner;

        public WorkdayContentMapperService(IUrlGenerator<AzureJob> urlGenerator, IValidIdentifierService validIdentifierService, IHtmlCleaner htmlCleaner) 
            : base(urlGenerator, validIdentifierService)
        {
            this.htmlCleaner = htmlCleaner;
        }


        /// <summary>
        /// Updates the content from the passed <see cref="WorkdayImportModel"/> model
        /// </summary>
        /// <param name="job">The job data</param>
        /// <param name="content">The content to update</param>
        /// <param name="alerts">Any alerts you wish to add to</param>
        public override Task UpdateContentWithAsync(AzureJob content, WorkdayImportModel job, List<AlertModel> alerts)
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

            content.Reference = job.Reference;
            content.Title = job.Title;
            content.DisplayDate = job.DisplayDate ?? DateTime.Now;

            content.Description = cleanedDescription;

            content.Teams = !string.IsNullOrEmpty(job.JobFamilyGroup) ? [new AzureJobTeam { Name = job.JobFamilyGroup }] : [];
            content.ContractType = job.ContractType;

            if (job.Locations != null)
            {
                content.Locations = job.Locations.Select(l => new AzureJobLocation()
                {
                    City = l.City,
                    Country = l.Country,
                    Region = l.Region,
                    Identifier = l.Name
                }).ToArray();
            }
            else
            {
                content.Locations = [];
            }

            content.ApplicationUrl = job.ApplicationUrl;
            content.Remote = job.Remote;
            content.WorkPattern = job.WorkType;

            // Populate additional text with fields that are useful for matching jobs and for searching

            content.AdditionalText = $"{string.Join(", ", content.Teams.Select(t => t.Name))} {content.WorkPattern} "; // this is for any other additional searchable text

            if (content.Locations.Length != 0)
            {
                var location = content.Locations.First();
                content.AdditionalText += $", {location.City}, {location.Region}, {location.Country}";
            }

            content.Salary = null; // if you have salary data then map it to the JobSalary object here.

            // Remember to call base class to generate Ids and URLs
            base.UpdateContentWithAsync(content, job, alerts);

            return Task.CompletedTask;
        }
    }
}
