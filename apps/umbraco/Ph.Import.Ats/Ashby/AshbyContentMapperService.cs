using Ph.Ats.Ashby.Models;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.Ashby
{
    /// <summary>
    /// Maps content from Ashby job models to Azure Search content models of <see cref="AzureJob"/>.
    /// </summary>
    public sealed class AshbyContentMapperService : AzureContentMapperBase<AzureJob, AshbyJob>
    {
        private readonly IHtmlCleaner htmlCleaner;

        public AshbyContentMapperService(IUrlGenerator<AzureJob> urlGenerator, IValidIdentifierService validIdentifierService, IHtmlCleaner htmlCleaner)
            : base(urlGenerator, validIdentifierService)
        {
            this.htmlCleaner = htmlCleaner;
        }

        /// <summary>
        /// Updates the Azure Search content from the supplied <see cref="AshbyJob"/> model.
        /// </summary>
        public override Task UpdateContentWithAsync(AzureJob content, AshbyJob job, List<AlertModel> alerts)
        {
            ArgumentNullException.ThrowIfNull(job);
            ArgumentNullException.ThrowIfNull(content);

            content.Title = job.Title;
            content.Reference = job.JobId ?? job.Id;
            content.DisplayDate = job.UpdatedAt; // could use PublishDate but this seems more accurate

            content.Description = htmlCleaner.CleanHtml(job.DescriptionHtml ?? job.DescriptionParts?.DescriptionBody?.Html);
            content.Summary = job.DescriptionSocial ?? SummaryHelper.GetSummaryFromPlainText(job.DescriptionParts?.DescriptionBody?.Plain ?? job.DescriptionPlain, 400);

            // Ashby can split the description up into 3 parts:
            content.AdditionalDescription1 = htmlCleaner.CleanHtml(job.DescriptionParts?.DescriptionOpening?.Html);
            content.AdditionalDescription2 = htmlCleaner.CleanHtml(job.DescriptionParts?.DescriptionBody?.Html);
            content.AdditionalDescription3 = htmlCleaner.CleanHtml(job.DescriptionParts?.DescriptionClosing?.Html);

            content.Teams = [new AzureJobTeam() { Name = job.DepartmentName, SubTeam = job.TeamName }];

            content.EmploymentType = job.EmploymentType;
            content.WorkPattern = job.WorkplaceType;
            content.Remote = job.IsRemote ?? false;

            content.ApplicationUrl = job.ApplyLink ?? job.ExternalLink;

            content.Locations = job.Locations.Select(l => new AzureJobLocation()
            {
                Identifier = l.Name ?? l.ExternalName ?? l.Id,
                City = l.Address?.PostalAddress?.AddressLocality,
                Country = l.Address?.PostalAddress?.AddressCountry,
                Region = l.Address?.PostalAddress?.AddressRegion
            }).ToArray();

            content.Salary = SalaryFromAshby(job);

            string isRemote = job.IsRemote.HasValue && job.IsRemote.Value == true ? "Remote" : string.Empty;

            content.AdditionalText = $"{job.Id} {job.JobId} {job.EmploymentType} {job.TeamName} {job.DepartmentName} {job.LocationName} {isRemote} {job.WorkplaceType}";

            base.UpdateContentWithAsync(content, job, alerts);

            return Task.CompletedTask;
        }

        private static AzureJobSalary? SalaryFromAshby(AshbyJob job)
        {
            if (job.Compensation == null)
            {
                return null;
            }

            AzureJobSalary salary = new()
            {
                Description = job.Compensation.CompensationTierSummary
            };

            var comp = job.Compensation.CompensationTiers?.FirstOrDefault()?.Components?.FirstOrDefault();

            if (comp == null)
            {
                return salary;
            }

            salary.Currency = comp.CurrencyCode;
            salary.Description = comp.Summary ?? job.Compensation.CompensationTierSummary;
            salary.MaxValue = (double?)comp.MaxValue;
            salary.MinValue = (double?)comp.MinValue;
            salary.Period = comp.Interval;

            return salary;
        }
    }
}
