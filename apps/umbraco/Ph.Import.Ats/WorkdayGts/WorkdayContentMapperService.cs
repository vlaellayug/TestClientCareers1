using Google.Cloud.Talent.V4;
using Ph.Ats.Workday.Models;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Gts.Api.Extensions;
using Ph.Gts.Api.Services;
using Ph.Gts.Import.Services;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.WorkdayGts
{
    /// <summary>
    /// Maps content from job models (fetched from Workday) to GTS content models <see cref="Job"/>
    /// </summary>
    public sealed class WorkdayContentMapperService : GtsContentMapperBase<Job, WorkdayImportModel>
    {
        private readonly IHtmlCleaner htmlCleaner;
        private readonly GtsCompanyService companyService;

        /// <summary>
        /// Instantiates the mapping service
        /// </summary>
        public WorkdayContentMapperService(IUrlGenerator<Job> jobUrlGenerator, IHtmlCleaner htmlCleaner, GtsCompanyService companyService, IValidIdentifierService validIdentifierService) 
            : base(jobUrlGenerator, validIdentifierService)
        {
            this.htmlCleaner = htmlCleaner ?? throw new ArgumentNullException(nameof(htmlCleaner));
            this.companyService = companyService;
        }

        /// <summary>
        /// Updates the content from the passed <see cref="WorkdayImportModel"/> model
        /// </summary>
        /// <param name="job">The job data</param>
        /// <param name="content">The content to update</param>
        /// <param name="alerts">Any alerts you wish to add to</param>
        public override async Task UpdateContentWithAsync(Job job, WorkdayImportModel n, List<AlertModel> alerts)
        {
            if (job == null)
            {
                throw new ArgumentNullException(nameof(job), "The job vacancy you passed is null");
            }

            if (n == null)
            {
                throw new ArgumentNullException(nameof(n), "The job content you are attempting to update is null");
            }

            var company = await companyService.GetDefaultCompanyAsync();

            job.CompanyAsCompanyName = company.CompanyName;

            job.ProcessingOptions = new Job.Types.ProcessingOptions
            {
                HtmlSanitization = HtmlSanitization.Disabled
            };

            job.Description = htmlCleaner.CleanHtml(n.Description);
            job.Department = n.JobFamilyGroup ?? string.Empty;
            job.PostingPublishTime = n.DisplayDate.HasValue ? Google.Protobuf.WellKnownTypes.Timestamp.FromDateTimeOffset(n.DisplayDate.Value) : Google.Protobuf.WellKnownTypes.Timestamp.FromDateTimeOffset(DateTimeOffset.Now);
            job.PostingRegion = n.WorkType != null && n.WorkType.Contains("remote", StringComparison.OrdinalIgnoreCase) ? PostingRegion.Telecommute : PostingRegion.Unspecified;

            job.Addresses.AddRange(n.Locations.Select(x => $"{x.City}, {x.Region}, {x.Country}"));

            if (n.ContractType != null)
            {
                if (n.ContractType.Contains("full", StringComparison.OrdinalIgnoreCase))
                {
                    job.EmploymentTypes.Add(EmploymentType.FullTime);
                }
                else if (n.ContractType.Contains("part", StringComparison.OrdinalIgnoreCase))
                {
                    job.EmploymentTypes.Add(EmploymentType.PartTime);
                }
                else if (n.ContractType.Contains("contract", StringComparison.OrdinalIgnoreCase))
                {
                    job.EmploymentTypes.Add(EmploymentType.Contractor);
                }
            }

            job.AddOrUpdateWorkPattern(n.WorkType);

            job.AddOrUpdateApplicationUrl(n.ApplicationUrl);

            if (n.JobFamilyGroup != null)
            {
                job.AddOrUpdateTeams(n.JobFamilyGroup.AsEnumerableOfOne());
            }

            // Remember to call base class to generate Ids and URLs
            await base.UpdateContentWithAsync(job, n, alerts);

            return;
        }
    }
}
