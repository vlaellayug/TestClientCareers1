using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.ContentApi.Contracts.Models;
using Ph.Gts.Api.Extensions;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Api.Models;
using Ph.JobsBoard.Apply;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Used to map a GTS job to an Umbraco <see cref="JobDetail"/> published content
    /// </summary>
    public sealed class GtsJobMapperService : IJobMapperService<GtsJobWithRelated>
    {
        private readonly IRelatedContentService relatedContentService;

        public GtsJobMapperService(IRelatedContentService relatedContentService)
        {
            this.relatedContentService = relatedContentService ?? throw new ArgumentNullException(nameof(relatedContentService));
        }

        /// <summary>
        /// This maps the Azure vacancy model to the Umbraco job detail page model
        /// </summary>
        /// <param name="jobWithRelated">The Azure job vacancy with related jobs</param>
        /// <param name="job">The Umbraco job detail page model</param>
        /// <param name="request">The current HTTP request</param>
        /// <param name="culture">The current culture</param>
        public void MapToUmbracoJob(GtsJobWithRelated jobWithRelated, JobDetail job, HttpRequest request, string culture)
        {
            var j = jobWithRelated.GtsJob ?? throw new ArgumentNullException(nameof(jobWithRelated), "Related GTS job is null");

            //job.GtsJob = j;

            job.AzureJob = j.ToAzureJobResult();
            job.InternalName = j.JobName.ToString();
            job.HeadingSetter = j.Title;
            job.Heading = new HtmlEncodedString(j.Title);
            job.DisplayDate = j.PostingPublishTime.ToDateTime();
            job.Reference = j.OriginalId();
            job.Identifier = j.RequisitionId;
            job.BodyText = new RichTextValue() { Markup = j.Description };
            job.Teams = j.Teams().Select(t => new AzureJobTeam { Name = t }).ToArray();
            job.Locations = j.Addresses.Select(l => new AzureJobLocation() { Identifier = l, City = l });

            // Map related jobs to RelatedJob objects
            job.RelatedJobs = (jobWithRelated.RelatedJobs ?? [])
                .Select(azureJob => new RelatedJob
                {
                    Id = azureJob.Id,
                    Title = azureJob.Title,
                    Url = azureJob.Url(culture),
                    Teams = azureJob.TeamDisplay,
                    Locations = azureJob.LocationDisplay,
                    DisplayDate = azureJob.DisplayDate.ToString("o"),
                    WorkPattern = azureJob.WorkPattern ?? string.Empty,
                    ContractType = azureJob.ContractType ?? string.Empty
                })
                .ToList();

            job.ApplicationUrl = j.ApplicationUrl();
            job.WorkPattern = j.WorkPattern();
            job.ContractType = j.EmploymentTypes?.FirstOrDefault().ToString();

            job.Salary = ConvertToSalary(j.CompensationInfo);

            // Team Pages
            job.TeamPageMap = relatedContentService.GetTeamPagesFromCategories(job.Teams.Select(t => t.Name ?? string.Empty));

            // This gets related content for city and then country
            job.LocationPageMap = relatedContentService.GetLocationPagesFromCategories(job.Locations.Select(l => l.City ?? l.Identifier));
            job.CountryPageMap = relatedContentService.GetLocationPagesFromCategories(job.Locations.Select(l => l.Country ?? string.Empty));

            // Mast Image
            if (job.TeamPageMap.Count != 0)
            {
                var teamPages = job.TeamPageMap.Where(x => x.Value != null);

                if (!job.AlwaysUseMastImage)
                {
                    job.MastImage = teamPages.SelectMany(x => x.Value?.MastImages ?? []).RandomElement()
                        ?? job.TeamPageMap.FirstOrDefault(x => x.Value != null && x.Value.HasMastImage).Value?.MastImage
                        ?? job.MastImage;
                }

                job.VideoUrl = teamPages.FirstOrDefault(x => x.Value != null && x.Value.HasSummaryVideo).Value?.SummaryVideo ?? job.VideoUrl;
            }

            // MetaData
            job.MetaTitle = $"{j.Title}, {j.Addresses.FirstOrDefault()}";
            job.MetaDescription = SummaryHelper.GetSummaryFromHtmlAsPlainText(j.Description ?? string.Empty, 400).ToString();

            // Application form page
            job.ApplicationFormPage = job.Parent?.FirstChild<ApplicationPageBase>();
        }

        private static AzureJobSalary? ConvertToSalary(CompensationInfo compensationInfo)
        {
            if (compensationInfo == null || compensationInfo.Entries == null)
            {
                return null;
            }

            var entry = compensationInfo.Entries.FirstOrDefault();

            if (entry != null)
            {
                var salary = new AzureJobSalary();

                if (entry.Range != null)
                {
                    salary.MinValue = entry.Range.MinCompensation.Units;
                    salary.MaxValue = entry.Range.MaxCompensation.Units;
                    salary.Currency = entry.Range.MinCompensation.CurrencyCode ?? entry.Range.MaxCompensation.CurrencyCode;
                    salary.Period = entry.Unit.ToString();
                }

                if (entry.Amount != null)
                {
                    salary.MinValue ??= salary.MaxValue = entry.Amount.Units;

                    salary.Currency = entry.Amount.CurrencyCode;
                    salary.Period = entry.Unit.ToString();
                    salary.Description = entry.Description;
                }
            }

            return null;
        }
    }
}
