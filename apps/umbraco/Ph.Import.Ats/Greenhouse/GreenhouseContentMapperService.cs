using System.Web;
using Ph.BasePackage.Models;
using Ph.Ats.Greenhouse.Models;
using Ph.Ats.Greenhouse.Services;
using Ph.Import.Core.Services;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.Greenhouse
{
    /// <summary>
    /// Maps content from job models (fetched from Greenhouse) to Azure Search content models of <see cref="AzureJob"/>
    /// </summary>
    public sealed class GreenhouseContentMapperService : AzureContentMapperBase<AzureJob, GreenhouseJob>
    {
        private readonly IHtmlCleaner htmlCleaner;

        public GreenhouseContentMapperService(IUrlGenerator<AzureJob> urlGenerator, IValidIdentifierService validIdentifierService, IHtmlCleaner htmlCleaner) 
            : base(urlGenerator, validIdentifierService)
        {
            this.htmlCleaner = htmlCleaner;
        }


        /// <summary>
        /// Updates the content from the passed <see cref="GreenhouseJob"/> model
        /// </summary>
        /// <param name="job">The job data</param>
        /// <param name="content">The content to update</param>
        /// <param name="alerts">List of alerts that can be added to, if required</param>
        public override Task UpdateContentWithAsync(AzureJob content, GreenhouseJob job, List<AlertModel> alerts)
        {
            if (job == null)
            {
                throw new ArgumentNullException(nameof(job), "The ATS job you passed is null");
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content), "The Azure job content you are attempting to update is null");
            }

            string cleanedDescription = htmlCleaner.CleanHtml(HttpUtility.HtmlDecode(job.Content)); // note we need to Decode the HTML as it's escaped

            content.Title = job.Title;
            content.Reference = !string.IsNullOrEmpty(job.RequisitionId) ? job.RequisitionId : job.Id.ToString();
            content.DisplayDate = job.UpdatedDate; // could also use FirstPublished date?
            content.Description = cleanedDescription;
            content.ApplicationUrl = job.AbsoluteUrl;

            content.Teams = job.Departments.Select(x => new AzureJobTeam { Name = x.Name }).ToArray();

            var locations = new List<AzureJobLocation>();
            string primaryLocation = job.Location?.Name.Trim() ?? string.Empty;

            if (job.OfficeLocations != null && job.OfficeLocations.Count != 0)
            {
                foreach (var office in job.OfficeLocations)
                {
                    var location = new AzureJobLocation()
                    {
                        Identifier = office.Name,
                        Country = office.Country,
                        Region = office.Region,
                        City = office.City
                    };

                    locations.Add(location);
                }
            }
            else
            {
                locations.Add(new AzureJobLocation()
                {
                    Identifier = primaryLocation,
                    City = primaryLocation
                });
            }

            content.Locations = locations.ToArray();

            content.Company = job.CompanyName;

            content.AdditionalText = string.Join(", ", content.Teams.Select(t => t.Name)) + " " + string.Join(", ", content.Locations.Select(x => x.Identifier + ", " + x.City + ", " + x.Region + ", " + x.Country));

            /** Metatdata-based values **/

            // The following rely on the metadata containing custom values. GreenhouseMetadataExtensions.cs  You *must* map the metadata IDs correctly for this to work.

            content.Remote = job.Metadata.GetRemoteStatus();

            content.Salary = job.Metadata.GetCurrencyRange().ToSalary();

            content.EmploymentType = job.Metadata.GetEmploymentType();

            content.WorkPattern = null; // there may be a Metadata for this...

            // Remember to call base class to generate Ids and URLs

            base.UpdateContentWithAsync(content, job, alerts);

            return Task.CompletedTask;
        }
    }
}
