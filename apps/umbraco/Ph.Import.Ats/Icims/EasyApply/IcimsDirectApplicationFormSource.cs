using System.Globalization;
using System.Text.Json;
using Ph.Ats.Icims.Models;
using Ph.Ats.Icims.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;

namespace Ph.Import.Ats.Icims.EasyApply
{
    /// <summary>
    /// Live source for iCIMS application forms — fetches the requisition from the iCIMS API,
    /// resolves its address references into structured locations, and packages the result
    /// (plus the raw job JSON for the form builder) into a provider-neutral
    /// <see cref="ApplicationFormSourceData"/>.
    /// </summary>
    public sealed class IcimsDirectApplicationFormSource : IApplicationFormSource
    {
        private const string PayloadFormat = "icims-job-v1";

        private readonly IIcimsJobBoardService jobBoardService;

        public IcimsDirectApplicationFormSource(IIcimsJobBoardService jobBoardService)
        {
            this.jobBoardService = jobBoardService;
        }

        public ApplicationFormProvider Provider => ApplicationFormProvider.Icims;

        public async Task<ApplicationFormSourceData> GetFormSourceDataAsync(ApplicationFormSourceRequest request, CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(request.JobId);

            var response = await jobBoardService.GetJob(request.JobId, ct);
            if (!response.Success || !response.HasModel)
            {
                throw new InvalidOperationException(
                    response.ErrorMessage ?? $"Unable to retrieve iCIMS job '{request.JobId}' for application rendering.");
            }

            var job = response.Model;

            // The single-job fetch path doesn't run the bulk address-resolution pass, so we
            // resolve every (companyId, addressId) pair on this requisition through the
            // service's cache before reading countries off them.
            await ResolveAddressesAsync(job, ct);

            var locations = BuildLocations(job);
            var locationDisplay = BuildLocationDisplay(job);
            var jobAttributes = BuildJobAttributes(job);

            var reference = !string.IsNullOrWhiteSpace(job.JobIdRef) ? job.JobIdRef : job.Identifier;

            return new ApplicationFormSourceData
            {
                Provider = Provider,
                SourceKind = "direct",
                LanguageCode = request.LanguageCode,
                JobId = job.Identifier,
                OriginalId = job.Identifier,
                Reference = reference ?? string.Empty,
                Title = job.Title,
                LocationDisplay = locationDisplay,
                Locations = locations,
                RawQuestionnairePayload = JsonSerializer.Serialize(job),
                PayloadFormat = PayloadFormat,
                JobAttributes = jobAttributes
            };
        }

        private async Task ResolveAddressesAsync(IcimsJob job, CancellationToken ct)
        {
            // Collect every reference up front so the same address is only fetched once.
            var pairs = new HashSet<(long CompanyId, long AddressId)>();

            if (job.JobLocation is { CompanyId: > 0, Id: > 0 } primary)
            {
                pairs.Add((primary.CompanyId, primary.Id));
            }

            if (job.AdditionalLocations is { Count: > 0 } extras)
            {
                foreach (var extra in extras)
                {
                    if (extra.Location is { CompanyId: > 0, Id: > 0 } loc)
                    {
                        pairs.Add((loc.CompanyId, loc.Id));
                    }
                }
            }

            var resolved = new Dictionary<(long, long), IcimsAddress?>();
            foreach (var pair in pairs)
            {
                resolved[pair] = await jobBoardService.GetAddressAsync(pair.CompanyId, pair.AddressId, ct);
            }

            if (job.JobLocation is { } p
                && resolved.TryGetValue((p.CompanyId, p.Id), out var pAddr))
            {
                p.Resolved = pAddr;
            }

            if (job.AdditionalLocations is { Count: > 0 } extras2)
            {
                foreach (var extra in extras2)
                {
                    if (extra.Location is { } loc
                        && resolved.TryGetValue((loc.CompanyId, loc.Id), out var addr))
                    {
                        loc.Resolved = addr;
                    }
                }
            }
        }

        private static IReadOnlyList<ApplicationFormSourceLocationData> BuildLocations(IcimsJob job)
        {
            var locations = new List<ApplicationFormSourceLocationData>();

            if (job.JobLocation is { } primary)
            {
                var data = ToLocationData(primary);
                if (data != null) locations.Add(data);
            }

            if (job.AdditionalLocations is { Count: > 0 } extras)
            {
                foreach (var extra in extras)
                {
                    if (extra.Location is { } loc)
                    {
                        var data = ToLocationData(loc);
                        if (data != null) locations.Add(data);
                    }
                }
            }

            return locations;
        }

        private static ApplicationFormSourceLocationData? ToLocationData(IcimsJobLocation location)
        {
            var resolved = location.Resolved;
            if (resolved is null)
            {
                // Fall back to the unparsed value string. We only surface it for display — the
                // submission mapper will never use this fallback because conditional rules read
                // from JobAttributes (which only get a country code when Resolved was non-null).
                return string.IsNullOrWhiteSpace(location.Value)
                    ? null
                    : new ApplicationFormSourceLocationData
                    {
                        Identifier = location.Id.ToString(CultureInfo.InvariantCulture),
                        Country = location.Value
                    };
            }

            return new ApplicationFormSourceLocationData
            {
                Identifier = location.Id.ToString(CultureInfo.InvariantCulture),
                City = resolved.AddressCity,
                Region = resolved.AddressState?.Value,
                Country = resolved.AddressCountry?.Value,
                CountryCode = resolved.AddressCountry?.Abbrev,
                PostalCode = resolved.AddressZip
            };
        }

        private static string? BuildLocationDisplay(IcimsJob job)
        {
            var primary = job.JobLocation;
            if (primary?.Resolved is { } resolved)
            {
                var parts = new[] { resolved.AddressCity, resolved.AddressCountry?.Value }
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToArray();
                return parts.Length > 0 ? string.Join(", ", parts) : null;
            }

            return string.IsNullOrWhiteSpace(primary?.Value) ? null : primary.Value;
        }

        private static IReadOnlyDictionary<string, string?> BuildJobAttributes(IcimsJob job)
        {
            var attributes = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["primaryCountryCode"] = job.JobLocation?.Resolved?.AddressCountry?.Abbrev,
                ["primaryCountryValue"] = job.JobLocation?.Resolved?.AddressCountry?.Value,
                ["primaryRegionCode"] = job.JobLocation?.Resolved?.AddressState?.Abbrev,
                ["employeeClassId"] = job.EmployeeClass?.Id,
                ["employeeClassValue"] = job.EmployeeClass?.Value,
                ["positionTypeId"] = job.PositionType?.Id,
                ["positionTypeValue"] = job.PositionType?.Value,
                ["hireTypeId"] = job.HireType?.Id,
                ["hireTypeValue"] = job.HireType?.Value,
                ["jobTypeId"] = job.JobType?.Id,
                ["jobTypeValue"] = job.JobType?.Value
            };

            if (job.AdditionalLocations is { Count: > 0 } extras)
            {
                var codes = extras
                    .Select(extra => extra.Location?.Resolved?.AddressCountry?.Abbrev)
                    .Where(code => !string.IsNullOrWhiteSpace(code))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                if (codes.Length > 0)
                {
                    attributes["additionalCountryCodes"] = string.Join(",", codes!);
                }
            }

            return attributes;
        }
    }
}
