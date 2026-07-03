using Microsoft.Spatial;
using Ph.Ats.MockAts.Models;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Geocoding.Services;
using Ph.Import.Ats.Geocoding;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.FakeAts
{
    /// <summary>
    /// This maps our fake vacancies to the Azure vacancy model.
    /// </summary>
    public class FakeJobContentMapperService : AzureContentMapperBase<AzureJob, FakeVacancy>
    {
        private const string SpanishCulture = "es";

        private readonly IGeocodingService geocodingService;

        public FakeJobContentMapperService(IUrlGenerator<AzureJob> urlGenerator, IValidIdentifierService validIdentifierService, IGeocodingService geocodingService)
            : base(urlGenerator, validIdentifierService)
        {
            this.geocodingService = geocodingService;
        }

        public override async Task UpdateContentWithAsync(AzureJob job, FakeVacancy n, List<AlertModel> alerts)
        {
            ArgumentNullException.ThrowIfNull(job);
            ArgumentNullException.ThrowIfNull(n);

            job.Description = n.Description;
            job.DisplayDate = n.CreateDate;
            job.UpdateDate = n.UpdateDate;
            job.ApplicationUrl = n.ApplicationUrl;
            job.ContractType = n.Type;
            job.Reference = n.Id.Length > 8 ? n.Id[..8] : n.Id;
            job.WorkPattern = n.WorkPattern;
            job.Division = n.Division;

            // Searchable Spanish fields with the Spanish analyzer.
            job.Title_Es = n.Title_Es ?? "[ES] " + n.Title;
            job.Description_Es = n.Description_Es ?? "[ES] " + n.Description;

            job.AdditionalDescription1 = n.AdditionalDescription;

            job.Teams = n.Teams.Select(t => new AzureJobTeam
            {
                Name = t.Name,
                SubTeam = t.SubTeam,
                Localizations =
                [
                    new AzureJobTeamLocalization
                    {
                        Culture = SpanishCulture,
                        Name = PrefixSpanish(t.Name),
                        SubTeam = PrefixSpanish(t.SubTeam)
                    }
                ]
            }).ToArray();

            job.Locations = n.Locations.Select(l => new AzureJobLocation
            {
                Identifier = l.City + ", " + l.Region,
                City = l.City,
                Country = l.Country,
                Region = l.Region,
                LocationPoint = l.Point != null
                    ? GeographyPoint.Create(l.Point.Latitude, l.Point.Longitude)
                    : null,
                Localizations =
                [
                    new AzureJobLocationLocalization
                    {
                        Culture = SpanishCulture,
                        City = PrefixSpanish(l.City),
                        Region = PrefixSpanish(l.Region),
                        Country = PrefixSpanish(l.Country)
                    }
                ]
            }).ToArray();

            job.Salary = new AzureJobSalary
            {
                Currency = n.Salary?.Currency,
                Description = n.Salary?.Description,
                MaxValue = n.Salary?.MaxValue,
                MinValue = n.Salary?.MinValue,
                Period = n.Salary?.Period,
            };

            job.LocalizedFields =
            [
                .. BuildSpanishLocalizedFields(n)
            ];

            job.AdditionalText =
                n.AdditionalText +
                $"{string.Join(", ", n.Teams.Select(t => t.ToString()))}, " +
                $"{string.Join(", ", n.Locations.Select(x => x.City + ", " + x.Region + ", " + x.Country))}, " +
                $"{job.WorkPattern}, {n.Type}";

            // Pass through the mock screening question JSON so the Mock EasyApply form source can render it.
            job.QuestionsRaw = n.QuestionsRaw;

            // Geocode any locations that don't already have a coordinate. This is a no-op unless geocoding
            // is enabled and configured (see GoogleApiConfig), so it is safe to call unconditionally. Any
            // per-location failures are reported as Warnings on the import via the alerts list. The default
            // overload builds the address from the location's components; pass a selector to customise it.
            await geocodingService.GeocodeMissingPointsAsync(job.Locations, alerts);

            // Remember to call base class to generate Ids and URLs.
            await base.UpdateContentWithAsync(job, n, alerts);
        }

        private static IEnumerable<AzureJobLocalizedField> BuildSpanishLocalizedFields(FakeVacancy vacancy)
        {
            if (!string.IsNullOrWhiteSpace(vacancy.Type))
            {
                yield return new AzureJobLocalizedField
                {
                    Field = nameof(AzureJob.ContractType),
                    Culture = SpanishCulture,
                    Value = PrefixSpanish(vacancy.Type)!
                };
            }

            if (!string.IsNullOrWhiteSpace(vacancy.WorkPattern))
            {
                yield return new AzureJobLocalizedField
                {
                    Field = nameof(AzureJob.WorkPattern),
                    Culture = SpanishCulture,
                    Value = PrefixSpanish(vacancy.WorkPattern)!
                };
            }

            if (!string.IsNullOrWhiteSpace(vacancy.Division))
            {
                yield return new AzureJobLocalizedField
                {
                    Field = nameof(AzureJob.Division),
                    Culture = SpanishCulture,
                    Value = PrefixSpanish(vacancy.Division)!
                };
            }
        }

        private static string? PrefixSpanish(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : "[ES] " + value;
        }
    }
}
