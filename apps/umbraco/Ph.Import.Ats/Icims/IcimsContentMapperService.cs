using System.Globalization;
using Ph.Ats.Icims.Models;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.Icims
{
    /// <summary>
    /// Maps iCIMS job models to <see cref="AzureJob"/>.
    /// </summary>
    /// <remarks>
    /// iCIMS splits a job description across several rich-text fields
    /// (<c>overview</c>, <c>responsibilities</c>, <c>qualifications</c>, plus the about-company /
    /// perks blocks). We surface them via the four <c>Description</c> / <c>AdditionalDescription</c>
    /// slots on <see cref="AzureJob"/> and assemble a plain-text summary for cards.
    /// </remarks>
    public sealed class IcimsContentMapperService : AzureContentMapperBase<AzureJob, IcimsJob>
    {
        private readonly IHtmlCleaner htmlCleaner;

        public IcimsContentMapperService(IUrlGenerator<AzureJob> urlGenerator, IValidIdentifierService validIdentifierService, IHtmlCleaner htmlCleaner)
            : base(urlGenerator, validIdentifierService)
        {
            this.htmlCleaner = htmlCleaner;
        }

        public override async Task UpdateContentWithAsync(AzureJob content, IcimsJob job, List<AlertModel> alerts)
        {
            ArgumentNullException.ThrowIfNull(job);
            ArgumentNullException.ThrowIfNull(content);

            await base.UpdateContentWithAsync(content, job, alerts);

            content.Title = job.JobTitle ?? string.Empty;
            content.Reference = !string.IsNullOrWhiteSpace(job.JobIdRef) ? job.JobIdRef! : job.Id.ToString(CultureInfo.InvariantCulture);
            content.DisplayDate = job.UpdatedDate?.UtcDateTime ?? job.CreatedDate?.UtcDateTime ?? DateTime.UtcNow;

            content.Description = htmlCleaner.CleanHtml(job.OverviewHtml);
            content.AdditionalDescription1 = htmlCleaner.CleanHtml(job.AboutCompanyHtml);
            content.AdditionalDescription2 = htmlCleaner.CleanHtml(job.ResponsibilitiesHtml);
            content.AdditionalDescription3 = htmlCleaner.CleanHtml(job.QualificationsHtml);

            content.Summary = SummaryHelper.GetSummaryFromHtmlAsPlainText(job.OverviewHtml ?? job.ResponsibilitiesHtml ?? string.Empty, 400);

            content.EmploymentType = StripIcimsIdPrefix(job.EmployeeClass?.Value ?? job.PositionType?.Value);
            content.ContractType = StripIcimsIdPrefix(job.HireType?.Value);
            content.ExperienceLevel = StripIcimsIdPrefix(job.PositionLevel?.Value);
            content.Company = StripIcimsIdPrefix(job.LegalEntity?.Value);
            content.WorkPattern = StripIcimsIdPrefix(job.JobType?.Value);

            content.Teams = BuildTeams(job);
            content.Division = StripIcimsIdPrefix(job.HierarchyT4?.Value ?? job.HierarchyT2?.Value);

            content.Locations = BuildLocations(job);

            content.ApplicationUrl = job.PortalUrl;

            content.AdditionalText = string.Join(
                " ",
                new[]
                {
                    job.Id.ToString(CultureInfo.InvariantCulture),
                    job.JobIdRef,
                    job.ExternalId,
                    StripIcimsIdPrefix(job.JobCategory),
                    StripIcimsIdPrefix(job.JobFamily),
                    StripIcimsIdPrefix(job.SubJobFamily),
                    job.RequisitionId,
                    StripIcimsIdPrefix(job.FlsaStatus?.Value),
                    job.HiringManager?.Value,
                    job.Recruiter?.Value,
                }.Where(s => !string.IsNullOrWhiteSpace(s)));
        }

        private static AzureJobTeam[] BuildTeams(IcimsJob job)
        {
            var primaryTeamName = StripIcimsIdPrefix(job.JobCategory ?? job.HierarchyT4?.Value ?? job.HierarchyT2?.Value);
            var subTeamName = StripIcimsIdPrefix(job.JobFamily ?? job.HierarchyT5?.Value ?? job.HierarchyT6?.Value);

            if (string.IsNullOrWhiteSpace(primaryTeamName) && string.IsNullOrWhiteSpace(subTeamName))
            {
                return [];
            }

            return [new AzureJobTeam { Name = primaryTeamName, SubTeam = subTeamName }];
        }

        /// <summary>
        /// Many iCIMS custom-field values are surfaced as <c>"{id} - {label}"</c> (e.g.
        /// <c>"156779 - MX Credit &amp; Credit Risk"</c>). We only want the label.
        /// Leaves the value untouched when it doesn't match that pattern, so values that
        /// just happen to start with a number (e.g. <c>"C7"</c>) are preserved.
        /// </summary>
        internal static string? StripIcimsIdPrefix(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            var trimmed = value.Trim();
            var separator = trimmed.IndexOf(" - ", StringComparison.Ordinal);
            if (separator <= 0)
            {
                return trimmed;
            }

            var prefix = trimmed[..separator];
            if (prefix.Length == 0 || !prefix.All(char.IsDigit))
            {
                return trimmed;
            }

            return trimmed[(separator + 3)..].TrimStart();
        }

        private static AzureJobLocation[] BuildLocations(IcimsJob job)
        {
            // iCIMS occasionally returns the primary job location again inside additionallocations,
            // or the same address attached more than once. Dedupe on Identifier (which embeds the
            // iCIMS location id), falling back to the city/country/address tuple when the id collides
            // across different physical addresses.
            var locations = new List<AzureJobLocation>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void Add(IcimsJobLocation source)
            {
                var built = BuildLocation(source);
                var key = !string.IsNullOrWhiteSpace(built.Identifier)
                    ? built.Identifier
                    : string.Join("|", built.City, built.Region, built.Country, built.Address);

                if (seen.Add(key))
                {
                    locations.Add(built);
                }
            }

            if (job.JobLocation is { } primary)
            {
                Add(primary);
            }

            if (job.AdditionalLocations is { Count: > 0 } extras)
            {
                foreach (var extra in extras)
                {
                    if (extra.Location is { } loc)
                    {
                        Add(loc);
                    }
                }
            }

            return [.. locations];
        }

        private static AzureJobLocation BuildLocation(IcimsJobLocation source)
        {
            // Prefer the structured address when iCIMS has been queried for the full address record;
            // otherwise fall back to best-effort parsing of the combined "value" string.
            if (source.Resolved is { } resolved)
            {
                var streetParts = new[] { resolved.AddressStreet1, resolved.AddressStreet2 }
                    .Where(s => !string.IsNullOrWhiteSpace(s));
                var street = string.Join(", ", streetParts);

                return new AzureJobLocation
                {
                    Identifier = $"{resolved.AddressCity}, {resolved.AddressCountry?.Value} ({source.Id.ToString(CultureInfo.InvariantCulture)})",
                    City = resolved.AddressCity,
                    Region = resolved.AddressState?.Value,
                    Country = resolved.AddressCountry?.Value,
                    CountryCode = resolved.AddressCountry?.Abbrev,
                    PostalCode = resolved.AddressZip,
                    Address = string.IsNullOrWhiteSpace(street) ? source.Value : street,
                };
            }

            // iCIMS location.value follows the "{code} - {city} - {address}" pattern. Drop the
            // leading numeric code (matches the prefix iCIMS uses on every other reference field).
            var raw = StripIcimsIdPrefix(source.Value)?.Trim() ?? string.Empty;
            string? city = null;
            string? region = null;
            string? country = null;
            string? address = raw;

            var dashParts = raw.Split(" - ", 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (dashParts.Length == 2)
            {
                city = dashParts[0];
                address = dashParts[1];

                var commaParts = address.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                if (commaParts.Length >= 2)
                {
                    region = commaParts[^2];
                    country = commaParts[^1];
                }
            }

            return new AzureJobLocation
            {
                Identifier = $"{city}, {country} ({source.Id.ToString(CultureInfo.InvariantCulture)})",
                City = city,
                Region = region,
                Country = country,
                Address = address,
            };
        }

    }
}
