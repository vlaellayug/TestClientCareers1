using System.Text;
using Ph.Ats.Lever.Models;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.Lever
{
    /// <summary>
    /// Maps content from job models (fetched from Lever) to Azure Search content models of <see cref="AzureJob"/>
    /// </summary>
    public sealed class LeverContentMapperService : AzureContentMapperBase<AzureJob, LeverJob>
    {
        private readonly IHtmlCleaner htmlCleaner;

        public LeverContentMapperService(IUrlGenerator<AzureJob> urlGenerator, IValidIdentifierService validIdentifierService, IHtmlCleaner htmlCleaner)
            : base(urlGenerator, validIdentifierService)
        {
            this.htmlCleaner = htmlCleaner;
        }

        /// <summary>
        /// Updates the content from the passed <see cref="LeverJob"/> model
        /// </summary>
        /// <param name="job">The Lever job data</param>
        /// <param name="content">The Azure Job content to update</param>
        /// <param name="alerts">Any alerts you wish to add to</param>
        public override Task UpdateContentWithAsync(AzureJob content, LeverJob job, List<AlertModel> alerts)
        {
            if (job == null)
            {
                throw new ArgumentNullException(nameof(job), "The ATS job you passed is null");
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content), "The Azure job content you are attempting to update is null");
            }

            htmlCleaner.Config.StripEmptyParagraphs = true;

            content.Title = job.Title;
            content.Reference = job.Reference;

            StringBuilder description = new(job.Description);

            // Here we just concatenate the list values to the job description, but you may use separate fields.

            if (job.Lists != null && job.Lists.Count > 0)
            {
                foreach (var item in job.Lists)
                {
                    if (item.Content.InvariantStartsWith("<li>"))
                    {
                        item.Content = "<ul>" + item.Content + "</ul>\n"; // Lever seem to have an issue with lists!
                    }

                    description.AppendFormat("<h3>{0}</h3>\n{1}\n", item.Text, item.Content);
                }
            }

            if (!string.IsNullOrEmpty(job.Additional))
            {
                description.Append('\n').AppendLine(job.Additional);
            }

            content.Description = htmlCleaner.CleanHtml(description.ToString());

            // If we want a summary, we can generate one from the plain text version of the job description

            if (job.DescriptionBodyPlain?.Length > 100)
            {
                content.Summary = SummaryHelper.GetSummaryFromPlainText(job.DescriptionBodyPlain, 600).ToString();
            }

            content.DisplayDate = DateTimeOffset.FromUnixTimeMilliseconds(job.CreatedAt).DateTime;
            content.ApplicationUrl = job.ApplyUrl;

            if (job.Categories != null)
            {
                content.ContractType = job.Categories.Commitment;

                // In Lever's structure, Department is the top-level grouping (Teams) and Team
                // sits beneath it (SubTeams). If no Department exists, Team is promoted to Teams instead.
                if (!string.IsNullOrEmpty(job.Categories.Department) && !string.IsNullOrEmpty(job.Categories.Team))
                {
                    content.Teams = [new AzureJobTeam { Name = job.Categories.Department, SubTeam = job.Categories.Team }];
                }
                else if (!string.IsNullOrEmpty(job.Categories.Department))
                {
                    content.Teams = [new AzureJobTeam { Name = job.Categories.Department }];
                }
                else if (!string.IsNullOrEmpty(job.Categories.Team))
                {
                    // Fallback: promote Team to top-level if no Department exists
                    content.Teams = [new AzureJobTeam { Name = job.Categories.Team }];
                }

                if (!string.IsNullOrEmpty(job.Categories.Location))
                {
                    // Note: Some clients might delimit the location with commas etc. so may need to parse these into indvidual location fields
                    content.Locations =
                    [
                        new() 
                        {
                            Identifier = job.Categories.Location,
                            City = job.Categories.Location,
                            Country = LocationHelper.GetCountryNameFromIso2CodeOrDefault(job.Country, job.Country),
                            CountryCode = job.Country
                        }
                    ];
                }

                content.AdditionalText = $"{string.Join(", ", content.Teams.Select(t => t.ToString()))} , {job.Categories.Commitment} , {job.Categories.Location} , {job.Country} , {job.WorkplaceType}";
            }

            content.WorkPattern = job.WorkplaceType;

            content.Salary = job.SalaryRange.ToSalary(job.SalaryDescriptionPlain);

            // If you want the opening and additional text as separate fields, you can do this:

            content.AdditionalDescription1 = job.Opening;
            content.AdditionalDescription2 = job.Additional;

            // Remember to call base class to generate Ids and URLs

            base.UpdateContentWithAsync(content, job, alerts);

            return Task.CompletedTask;
        }
    }
}
