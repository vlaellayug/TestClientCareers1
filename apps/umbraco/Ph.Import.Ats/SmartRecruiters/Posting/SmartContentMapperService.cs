using Microsoft.Spatial;
using Ph.Ats.SmartRecruiters.Models.Json.Posting;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.SmartRecruiters.Posting
{
    /// <summary>
    /// Maps content from job models (fetched from SmartRecruiters) to Azure Search content models of <see cref="AzureJob"/>
    /// </summary>
    public sealed class SmartContentMapperService : AzureContentMapperBase<AzureJob, PostingDetail>
    {
        private readonly IHtmlCleaner htmlCleaner;

        public SmartContentMapperService(IUrlGenerator<AzureJob> urlGenerator, IValidIdentifierService validIdentifierService, IHtmlCleaner htmlCleaner)
            : base(urlGenerator, validIdentifierService)
        {
            this.htmlCleaner = htmlCleaner;
        }


        /// <summary>
        /// Updates the content from the passed <see cref="PostingDetail"/> model
        /// </summary>
        /// <param name="job">The job data</param>
        /// <param name="content">The content to update</param>
        /// <param name="alerts">Any alerts you wish to add to</param>
        public override Task UpdateContentWithAsync(AzureJob content, PostingDetail job, List<AlertModel> alerts)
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
            content.DisplayDate = job.ReleasedDate;
            content.Company = job.Company?.Name;
            content.ExperienceLevel = job.ExperienceLevel?.Label;
            content.EmploymentType = job.TypeOfEmployment?.Label;
            content.ContractType = job.TypeOfEmployment?.Label; // same as EmploymentType

            content.ApplicationUrl = job.ApplyUrl;

            string? team = job.Department?.Label ?? job.Industry?.Label ?? job.Function?.Label; // normally you'd have just one of these

            content.AdditionalText = (job.Department?.Label + " , " + job.Department?.Description + " , " + job.Industry?.Label + " , " + job.Function?.Label + " , " + job.Location?.City + " , " + job.Location?.Country).Trim();

            if (!string.IsNullOrEmpty(team))
            {
                content.Teams = [new AzureJobTeam { Name = team }];
            }

            if (job.Location != null)
            {
                // As SR only sends country code we need to map it to get the full country name

                if (!LocationHelper.TryGetCountryNameFromIso2Code(job.Location.Country, out string? country))
                {
                    country = job.Location.Country;
                }

                content.Locations =
                [
                   new AzureJobLocation()
                   {
                       Identifier = job.Location.FullLocation ?? job.Location.City,
                       City = job.Location.City,
                       CountryCode = job.Location.Country,
                       Country = country,
                       Region = job.Location.Region,
                       Address = job.Location.Address,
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

                content.Description = string.Empty;

                if (sections.JobDescription != null)
                {
                    content.Description += string.Format("<h3>{0}</h3>{1}", sections.JobDescription.Title, htmlCleaner.CleanHtml(sections.JobDescription.Text));
                }

                if (sections.Qualifications != null)
                {
                    content.Description += string.Format("<h3>{0}</h3>{1}", sections.Qualifications.Title, htmlCleaner.CleanHtml(sections.Qualifications.Text));
                }

                if (sections.AdditionalInformation != null)
                {
                    content.Description += string.Format("<h3>{0}</h3>{1}", sections.AdditionalInformation.Title, htmlCleaner.CleanHtml(sections.AdditionalInformation.Text));
                }

                if (sections.CompanyDescription != null)
                {
                    content.Description += string.Format("<h3>{0}</h3>{1}", sections.CompanyDescription.Title, htmlCleaner.CleanHtml(sections.CompanyDescription.Text));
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
