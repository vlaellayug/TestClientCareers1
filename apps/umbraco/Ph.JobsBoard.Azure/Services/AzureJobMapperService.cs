using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.ContentApi.Contracts.Models;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Api.Models;
using Ph.JobsBoard.Apply;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Used to map an Azure job to an Umbraco <see cref="JobDetail"/> published content
    /// </summary>
    public sealed class AzureJobMapperService : IJobMapperService<AzureJobWithRelated>
    {
        private readonly IRelatedContentService relatedContentService;
        private readonly IApplicationUrlService applicationUrlService;
        private readonly IOptions<FeaturesConfig> featuresConfig;
        private readonly IJobResultLocalizer jobResultLocalizer;
        private readonly IAdditionalDetailsBuilder additionalDetailsBuilder;

        public AzureJobMapperService(IRelatedContentService relatedContentService, IApplicationUrlService applicationUrlService, IOptions<FeaturesConfig> featuresConfig, IJobResultLocalizer jobResultLocalizer, IAdditionalDetailsBuilder additionalDetailsBuilder)
        {
            this.relatedContentService = relatedContentService ?? throw new ArgumentNullException(nameof(relatedContentService));
            this.applicationUrlService = applicationUrlService ?? throw new ArgumentNullException(nameof(applicationUrlService));
            this.featuresConfig = featuresConfig;
            this.jobResultLocalizer = jobResultLocalizer ?? throw new ArgumentNullException(nameof(jobResultLocalizer));
            this.additionalDetailsBuilder = additionalDetailsBuilder ?? throw new ArgumentNullException(nameof(additionalDetailsBuilder));
        }

        /// <summary>
        /// This maps the Azure vacancy model to the Umbraco job detail page model
        /// </summary>
        /// <param name="j">The Azure job vacancy</param>
        /// <param name="job">The Umbraco job detail page model</param>
        /// <param name="request">The current HTTP request</param>
        /// <param name="culture">The current culture</param>
        public void MapToUmbracoJob(AzureJobWithRelated j, JobDetail job, HttpRequest request, string culture)
        {
            job.AzureJob = j;
            job.Reference = j.Reference;
            job.InternalName = j.Identifier;
            job.Identifier = j.Id;

            // Apply culture-specific field substitution. The localizer is a no-op when
            // multilingual support is disabled or the requested culture matches the default.
            jobResultLocalizer.Apply(j, culture);

            var title = j.Title;
            var description = j.Description;

            job.Heading = new HtmlEncodedString(title);
            job.HeadingSetter = title;
            job.ApplicationUrl = applicationUrlService.GetApplicationUrl(j, culture);
            job.BodyText = new RichTextValue() { Markup = description };
            job.ContractType = j.ContractType;
            job.EmploymentType = j.EmploymentType;
            job.ExperienceLevel = j.ExperienceLevel;
            job.Company = j.Company;
            job.Division = j.Division;
            job.DateModified = j.UpdateDate ?? job.UpdateDate;
            job.DisplayDate = j.DisplayDate;

            jobResultLocalizer.ApplyAll(j.RelatedJobs ?? [], culture);

            // Map related jobs to RelatedJob objects
            job.RelatedJobs = (j.RelatedJobs ?? [])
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

            job.WorkPattern = !string.IsNullOrEmpty(j.WorkPattern) ? j.WorkPattern : j.Remote ? "Remote" : null;
            job.Remote = j.Remote;
            job.Salary = j.Salary;
            job.AdditionalDescription1 = !string.IsNullOrEmpty(j.AdditionalDescription1) ? new HtmlEncodedString(j.AdditionalDescription1) : null;
            job.AdditionalDescription2 = !string.IsNullOrEmpty(j.AdditionalDescription2) ? new HtmlEncodedString(j.AdditionalDescription2) : null;
            job.AdditionalDescription3 = !string.IsNullOrEmpty(j.AdditionalDescription3) ? new HtmlEncodedString(j.AdditionalDescription3) : null;

            // Team Pages
            job.Teams = j.Teams;

            // Additional detail rows (labels localised against the request culture)
            job.AdditionalDetails = additionalDetailsBuilder.Build(job, culture);

            // This gets related content for team and then sub team
            job.TeamPageMap = relatedContentService.GetTeamPagesFromCategories(j.Teams.Select(t => t.Name ?? string.Empty));
            job.SubTeamPageMap = relatedContentService.GetTeamPagesFromCategories(j.Teams.Select(t => t.SubTeam ?? string.Empty));

            // Location Pages
            job.Locations = j.Locations;

            // This gets related content for city and then country
            job.LocationPageMap = relatedContentService.GetLocationPagesFromCategories(j.Locations.Select(l => l.City ?? l.Identifier));
            job.CountryPageMap = relatedContentService.GetLocationPagesFromCategories(j.Locations.Select(l => l.Country ?? string.Empty));

            // Mast Image
            if (job.TeamPageMap.Count != 0)
            {
                var teamPages = job.TeamPageMap.Where(x => x.Value != null).ToArray();

                if (!job.AlwaysUseMastImage)
                {
                    job.MastImage = teamPages.SelectMany(x => x.Value?.MastImages ?? []).RandomElement()
                        ?? job.TeamPageMap.FirstOrDefault(x => x.Value != null && x.Value.HasMastImage).Value?.MastImage
                        ?? job.MastImage;

                    job.VideoUrl = teamPages.FirstOrDefault(x => x.Value != null && x.Value.HasSummaryVideo).Value?.SummaryVideo ?? job.VideoUrl;
                }

                if (j.PrimaryLocationPoint != null && !j.PrimaryLocationPoint.IsEmpty)
                {
                    job.LatLng = new BasePackage.Models.LatLng(j.PrimaryLocationPoint.Latitude, j.PrimaryLocationPoint.Longitude);
                }

                // MetaData (use culture-specific title if available)
                job.MetaTitle = $"{title}, {j.LocationDisplay}";

                if (!string.IsNullOrWhiteSpace(j.Summary))
                {
                    job.MetaDescription = SummaryHelper.GetSummaryFromPlainText(j.Summary, 400).ToString();
                }
                else
                {
                    job.MetaDescription = SummaryHelper.GetSummaryFromHtmlAsPlainText(description ?? string.Empty, 400).ToString();
                }

                // Application form page - this is based on the form provider configured in the features config

                if (ApplyPageHelper.TryGetApplyPageAlias(featuresConfig.Value.ApplicationFormProvider, out var applyPageAlias))
                {
                    job.ApplicationFormPage = job.Parent?.FirstChildOfType(applyPageAlias) as ApplicationPageBase;
                }
            }
        }
    }
}
