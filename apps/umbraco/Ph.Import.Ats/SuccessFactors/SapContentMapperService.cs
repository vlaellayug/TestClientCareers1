using Ph.Ats.SuccessFactors.Models;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.SuccessFactors
{
    /// <summary>
    /// Maps content from job models (fetched from SuccessFactors) to Azure Search content models of <see cref="AzureJob"/>
    /// </summary>
    public sealed class SapContentMapperService : AzureContentMapperBase<AzureJob, JobRequisition>
    {
        private readonly IHtmlCleaner htmlCleaner;

        public SapContentMapperService(IUrlGenerator<AzureJob> urlGenerator, IValidIdentifierService validIdentifierService, IHtmlCleaner htmlCleaner)
                : base(urlGenerator, validIdentifierService)
        {
            this.htmlCleaner = htmlCleaner;
        }

        /// <summary>
        /// Updates the content from the passed <see cref="JobRequisition"/> model
        /// </summary>
        /// <param name="job">The SF job data</param>
        /// <param name="content">The Azure content to update</param>
        /// <param name="alerts">Any alerts you wish to add to</param>
        public override Task UpdateContentWithAsync(AzureJob content, JobRequisition job, List<AlertModel> alerts)
        {
            if (job == null)
            {
                throw new ArgumentNullException(nameof(job), "The SuccessFactors job vacancy you passed is null");
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content), "The Azure job content you are attempting to update is null");
            }

            var jobLocale = (job.JobReqLocales.Results?.FirstOrDefault(locale => string.Equals(locale.Locale, job.DefaultLanguage, StringComparison.OrdinalIgnoreCase))
                ?? job.JobReqLocales.Results?.FirstOrDefault(x => x.JobTitle != null || x.ExternalTitle != null))
                ?? throw new InvalidOperationException($"The SuccessFactors job {job.JobReqId} vacancy does not contain any locale information");

            var title = !string.IsNullOrEmpty(jobLocale.ExternalTitle) ? jobLocale.ExternalTitle : jobLocale.JobTitle;
            var description = !string.IsNullOrEmpty(jobLocale.ExternalJobDescription) ? jobLocale.ExternalJobDescription : jobLocale.JobDescription;

            if (!string.IsNullOrEmpty(title))
            {
                alerts.Add(new AlertModel
                {
                    AlertType = AlertType.Warning,
                    Message = $"The SuccessFactors job {job.JobReqId} vacancy doesn't have a title"
                });
            }

            content.Title = title ?? "[No Title]";
            content.Reference = job.JobReqId;
            content.Description = this.htmlCleaner.CleanHtml(description);
            content.DisplayDate = job.LastModifiedDateTime ?? job.CreatedDateTime;

            content.Summary = BasePackage.Helpers.SummaryHelper.GetSummaryFromHtmlAsPlainText(content.Description, 400).ToString();

            content.AdditionalDescription1 = !string.IsNullOrEmpty(jobLocale.ExternalHeader) ? this.htmlCleaner.CleanHtml(jobLocale.ExternalHeader) : null;
            content.AdditionalDescription2 = !string.IsNullOrEmpty(jobLocale.ExternalFooter) ? this.htmlCleaner.CleanHtml(jobLocale.ExternalFooter) : null;

            // In SAP's structure, Division is the top-level grouping (Teams) and Department
            // sits beneath it (SubTeams). If no Division exists, Department is promoted to Teams instead.
            var team = job.Division?.NameLocalized ?? job.DivisionCode ?? string.Empty;
            var subTeam = job.Department?.NameLocalized ?? job.DepartmentCode ?? string.Empty;

            if (!string.IsNullOrEmpty(team) && !string.IsNullOrEmpty(subTeam))
            {
                content.Teams = [new AzureJobTeam { Name = team, SubTeam = subTeam }];
            }
            else if (!string.IsNullOrEmpty(team))
            {
                content.Teams = [new AzureJobTeam { Name = team }];
            }
            else if (!string.IsNullOrEmpty(subTeam))
            {
                // Fallback: promote Department to top-level if no Division exists
                content.Teams = [new AzureJobTeam { Name = subTeam }];
            }

            content.Company = job.BusinessUnit?.NameLocalized;
            content.EmploymentType = job.EmploymentType;

            if (job.HasLocations)
            {
                List<AzureJobLocation> locations = [];

                foreach (var locationCollection in job.Locations.Results ?? [])
                {
                    foreach (var location in locationCollection.Value?.Results?.WhereNotNull() ?? [])
                    {
                        locations.Add(new AzureJobLocation()
                        {
                            City = !string.IsNullOrEmpty(location.Address?.City) ? location.Address.City : location.Name,
                            Region = location.Address?.State ?? location.Address?.Province,
                            Country = job.Country ?? location.Address?.CountryCode,
                            CountryCode = location.Address?.CountryCode,
                            Address = $"{location.Address?.Address1} {location.Address?.Address2} {location.Address?.Address3} {location.Address?.Address4}".Trim(),
                            PostalCode = location.Address?.ZipCode,
                            Identifier = location.Name ?? job.LocationCode ?? location.ExternalCode,
                        });
                    }
                }

                content.Locations = locations.ToArray();
            }

            content.Salary = CreateJobSalary(job);

            content.AdditionalText = $"{string.Join(", ", content.Teams.Select(t => t.ToString()))} {job.DefaultLanguage} {job.JobCode} {job.DepartmentCode} {job.DivisionCode} {job.LocationCode} {job.Country}".Trim();

            // Remember to call base class to generate Ids and URLs
            base.UpdateContentWithAsync(content, job, alerts);

            return Task.CompletedTask;
        }

        private static AzureJobSalary? CreateJobSalary(JobRequisition job)
        {
            AzureJobSalary salary = new()
            {
                Currency = job.Currency,
                Period = job.SalRateType,
                Description = job.SalaryComment,
                MinValue = double.TryParse(job.SalaryMin, out double minValue) ? minValue : null,
                MaxValue = double.TryParse(job.SalaryMax, out double maxValue) ? maxValue : null,
            };

            return salary;
        }
    }
}
