using Microsoft.Spatial;
using Ph.Ats.SmartRecruiters.Models.Json.JobsApi;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.SmartRecruiters.JobsApi
{
    /// <summary>
    /// Maps content from job models (fetched from SmartRecruiters) to Azure Search content models of <see cref="AzureJob"/>
    /// </summary>
    public sealed class SmartContentMapperService : AzureContentMapperBase<AzureJob, JobDetail>
    {
        private readonly IHtmlCleaner htmlCleaner;

        public SmartContentMapperService(IUrlGenerator<AzureJob> urlGenerator, IValidIdentifierService validIdentifierService, IHtmlCleaner htmlCleaner) 
            : base(urlGenerator, validIdentifierService)
        {
            this.htmlCleaner = htmlCleaner;
        }

        /// <summary>
        /// Updates the content from the passed <see cref="JobDetail"/> model
        /// </summary>
        /// <param name="job">The job data</param>
        /// <param name="content">The content to update</param>
        /// <param name="alerts">Any alerts to add to</param>
        public override Task UpdateContentWithAsync(AzureJob content, JobDetail job, List<AlertModel> alerts)
        {
            if (job == null)
            {
                throw new ArgumentNullException(nameof(job), "The ATS job you passed is null");
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content), "The Azure job content you are attempting to update is null");
            }

            content.Title = job.Title;
            content.Reference = job.RefNumber;
            content.DisplayDate = job.CreatedOn;
            content.ContractType = job.TypeOfEmployment?.Label;
            content.EmploymentType = job.TypeOfEmployment?.Label;
            content.ExperienceLevel = job.ExperienceLevel?.Label;

            content.ApplicationUrl = job.Actions?.ApplyOnWeb?.Url ?? string.Empty;

            string? team = job.Department?.Label ?? job.Department?.Description ?? job.Industry?.Label ?? job.Function?.Label; // normally you'd have just one of these

            if (!string.IsNullOrEmpty(team))
            {
                content.Teams = [new AzureJobTeam { Name = team }];
            }

            content.AdditionalText = job.Department?.Label + " , " + job.Industry?.Label + " , " + job.Function?.Label + " , " + job.Location?.City + " , " + job.Location?.Country + ", " + job.EeoCategory?.Label;

            if (job.Location != null)
            {
                content.Locations =
                [
                   new AzureJobLocation()
                   {
                       Identifier = job.Location.City,
                       City= job.Location.City,
                       Country = job.Location.Country,
                       CountryCode = job.Location.CountryCode,
                       Region = job.Location.Region,
                       PostalCode = job.Location.PostalCode,
                       LocationPoint = CreateGeographyPoint(job.Location.Latitude, job.Location.Longitude)
                   }
                ];

                content.Remote = job.Location.Remote;
            }

            // Normally you'd have these as separate fields, but for the generic implementation we concact all together

            if (job.JobAd != null && job.JobAd.Sections != null)
            {
                var sections = job.JobAd.Sections;

                if (sections.JobDescription != null)
                {
                    content.Description = string.Format("<h3>{0}</h3>{1}", sections.JobDescription.Title, htmlCleaner.CleanHtml(sections.JobDescription.Text));
                }

                if (sections.Qualifications != null)
                {
                    content.Description = string.Format("<h3>{0}</h3>{1}", sections.Qualifications.Title, htmlCleaner.CleanHtml(sections.Qualifications.Text));
                }

                if (sections.AdditionalInformation != null)
                {
                    content.Description = string.Format("<h3>{0}</h3>{1}", sections.AdditionalInformation.Title, htmlCleaner.CleanHtml(sections.AdditionalInformation.Text));
                }

                if (sections.CompanyDescription != null)
                {
                    content.Description = string.Format("<h3>{0}</h3>{1}", sections.CompanyDescription.Title, htmlCleaner.CleanHtml(sections.CompanyDescription.Text));
                }
            }

            // Remember to call base class to generate Ids and URLs

            base.UpdateContentWithAsync(content, job, alerts);

            return Task.CompletedTask;
        }

        private static GeographyPoint? CreateGeographyPoint(string? latitude, string? longitude)
        {
            if (!double.TryParse(latitude, out double lat) || !double.TryParse(longitude, out double lng))
            {
                return null;
            }

            if (!LatLng.IsValid(lat, lng))
            {
                return null;
            }

            return GeographyPoint.Create(lat, lng);
        }
    }
}
