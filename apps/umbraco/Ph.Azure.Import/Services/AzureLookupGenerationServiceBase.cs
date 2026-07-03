using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Search;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;
using Ph.Import.Core;
using Ph.Import.Core.Localization;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// The Azure lookup generation service that handles writing lookups (filters) to disk as JSON
    /// </summary>
    public abstract class AzureLookupGenerationServiceBase : LookupGenerationServiceBase<AzureJob>
    {
        private readonly IOptions<MultilingualSearchOptions> multilingualOptions;
        private readonly IJobLookupTranslator lookupTranslator;

        protected AzureLookupGenerationServiceBase(
            IOptions<ImportConfig> importConfigOptions,
            ILogger<LookupGenerationServiceBase<AzureJob>> logger,
            IImportHubClientService hubClientService,
            IWebHostEnvironment webHostEnvironment,
            AppCaches appCaches,
            IOptions<MultilingualSearchOptions> multilingualOptions,
            IJobLookupTranslator lookupTranslator)
            : base(importConfigOptions, logger, hubClientService, webHostEnvironment, appCaches)
        {
            this.multilingualOptions = multilingualOptions ?? throw new ArgumentNullException(nameof(multilingualOptions));
            this.lookupTranslator = lookupTranslator ?? throw new ArgumentNullException(nameof(lookupTranslator));
        }

        /// <summary>
        /// Maps a flat lookup file name (without extension) to the AzureJob property whose distinct values it holds.
        /// Used to find the source values that need translating for each <see cref="MultilingualSearchOptions.LocalizedFacetFields"/> entry.
        /// </summary>
        private static readonly Dictionary<string, string> LocalizableLookupFields = new(StringComparer.OrdinalIgnoreCase)
        {
            ["contractTypes"] = nameof(AzureJobResult.ContractType),
            ["employmentTypes"] = nameof(AzureJobResult.EmploymentType),
            ["workPatterns"] = nameof(AzureJobResult.WorkPattern),
            ["companies"] = nameof(AzureJobResult.Company),
            ["experienceLevels"] = nameof(AzureJobResult.ExperienceLevel),
            ["divisions"] = nameof(AzureJobResult.Division),
            ["countries"] = nameof(AzureJobLocation.Country),
            ["regions"] = nameof(AzureJobLocation.Region),
            ["cities"] = nameof(AzureJobLocation.City),
            ["teams"] = nameof(AzureJobTeam.Name),
            ["subTeams"] = nameof(AzureJobTeam.SubTeam)
        };

        /// <summary>
        /// Generates the lookups and persists to disk from the passed list of jobs
        /// </summary>
        /// <param name="jobs">The jobs to generate the lookups from</param>
        /// <returns>A list of alerts</returns>
        /// <remarks>
        /// This iterates over all jobs and extracts unique lists of each <see cref="AzureJobLocation"/> property (Country, Region, City) and serialises them to disk
        /// If the location contains Country and/or Region information as well as City it will create a nested hierarchical list preserving the relation between the two
        /// This allows the JobBoardDataService to efficiently generate lookups
        /// </remarks>
        public override async Task<List<AlertModel>> GenerateLookupsAsync(IEnumerable<AzureJob> jobs, CancellationToken cancellationToken = default)
        {
            var jobList = jobs?.ToList() ?? [];

            if (jobList.Count == 0)
            {
                return [new AlertModel(AlertType.Danger, "The Azure job vacancies list was null or empty so couldn't generate lookups.")];
            }

            await hubClientService.SendAlertAsync(new AlertModel(AlertType.Info, "About to generate lookups from the Azure Jobs collection..."), cancellationToken);

            var alerts = new List<AlertModel>();

            // Location Mappings
            var countryRegionMapping = new Dictionary<string, HashSet<string>>();
            var regionCityMapping = new Dictionary<string, HashSet<string>>();
            var countryCityMapping = new Dictionary<string, HashSet<string>>();
            var identifiers = new Dictionary<string, string>();

            // Team Mappings
            var teamSubTeamMapping = new Dictionary<string, HashSet<string>>();

            // Flat Lists
            var countries = new HashSet<string>();
            var regions = new HashSet<string>();
            var cities = new HashSet<string>();
            var teams = new HashSet<string>();
            var subTeams = new HashSet<string>();
            var contractTypes = new HashSet<string>();
            var employmentTypes = new HashSet<string>();
            var workPatterns = new HashSet<string>();
            var companies = new HashSet<string>();
            var experienceLevels = new HashSet<string>();
            var divisions = new HashSet<string>();
            var references = new HashSet<string>(); // For debug

            // Populate EVERYTHING in one pass
            foreach (var job in jobList)
            {
                // Add to simple flat lists
                AddToList(contractTypes, job.ContractType);
                AddToList(employmentTypes, job.EmploymentType);
                AddToList(workPatterns, job.WorkPattern);
                AddToList(companies, job.Company);
                AddToList(experienceLevels, job.ExperienceLevel);
                AddToList(divisions, job.Division);

                if (webHostEnvironment.IsDevelopment())
                {
                    AddToList(references, job.Reference);
                }

                // Team to Sub Team mapping
                foreach (var team in job.Teams)
                {
                    AddToList(teams, team.Name);
                    AddToList(subTeams, team.SubTeam);
                    AddToMapping(teamSubTeamMapping, team.Name, team.SubTeam);
                }

                // Location Logic
                foreach (var location in job.Locations)
                {
                    AddToList(countries, location.Country);
                    AddToList(regions, location.Region);
                    AddToList(cities, location.City);

                    AddToMapping(countryRegionMapping, location.Country, location.Region);
                    AddToMapping(countryCityMapping, location.Country, location.City);
                    AddToMapping(regionCityMapping, location.Region, location.City);

                    if (!string.IsNullOrEmpty(location.Identifier) && !string.IsNullOrEmpty(location.City))
                    {
                        identifiers.TryAdd(location.City, location.Identifier);
                    }
                }
            }

            // Write all files from the pre-populated collections
            var lookUpFolder = await CreateLookUpCacheFolder(cancellationToken);

            var tasks = new List<Task<AlertModel>>
            {
                WriteListAsJsonAsync(lookUpFolder, "teams.json", teams.OrderBy(x => x), cancellationToken),
                WriteListAsJsonAsync(lookUpFolder, "subTeams.json", subTeams.OrderBy(x => x), cancellationToken),
                WriteDictionaryAsJson(lookUpFolder, "teamSubTeam.json", teamSubTeamMapping.ToOrderedDictionary(), cancellationToken),

                WriteListAsJsonAsync(lookUpFolder, "contractTypes.json", contractTypes.OrderBy(x => x), cancellationToken),
                WriteListAsJsonAsync(lookUpFolder, "employmentTypes.json", employmentTypes.OrderBy(x => x), cancellationToken),
                WriteListAsJsonAsync(lookUpFolder, "workPatterns.json", workPatterns.OrderBy(x => x), cancellationToken),
                WriteListAsJsonAsync(lookUpFolder, "companies.json", companies.OrderBy(x => x), cancellationToken),
                WriteListAsJsonAsync(lookUpFolder, "experienceLevels.json", experienceLevels.OrderBy(x => x), cancellationToken),
                WriteListAsJsonAsync(lookUpFolder, "divisions.json", divisions.OrderBy(x => x), cancellationToken),

                WriteDictionaryAsJson(lookUpFolder, "countryRegion.json", countryRegionMapping.ToOrderedDictionary(), cancellationToken),
                WriteDictionaryAsJson(lookUpFolder, "regionCity.json", regionCityMapping.ToOrderedDictionary(), cancellationToken),
                WriteDictionaryAsJson(lookUpFolder, "countryCity.json", countryCityMapping.ToOrderedDictionary(), cancellationToken),
                WriteListAsJsonAsync(lookUpFolder, "countries.json", countries.OrderBy(x => x), cancellationToken),
                WriteListAsJsonAsync(lookUpFolder, "regions.json", regions.OrderBy(x => x), cancellationToken),
                WriteListAsJsonAsync(lookUpFolder, "cities.json", cities.OrderBy(x => x), cancellationToken),
                WriteDictionaryAsJson(lookUpFolder, "identifiers.json", identifiers, cancellationToken)
            };

            if (webHostEnvironment.IsDevelopment())
            {
                // Add the pre-populated references list
                tasks.Add(WriteListAsJsonAsync(lookUpFolder, "references.json", references, cancellationToken));
            }

            var alertsFromWrites = await Task.WhenAll(tasks);
            alerts.AddRange(alertsFromWrites);

            // Optional: emit *.localized.json files for sites that have multilingual lookups enabled.
            var localizedAlerts = await GenerateLocalizedLookupsAsync(
                lookUpFolder,
                jobList,
                contractTypes, employmentTypes, workPatterns, companies, experienceLevels, divisions,
                countries, regions, cities, teams, subTeams,
                cancellationToken);
            alerts.AddRange(localizedAlerts);

            // clear cache
            base.ClearLookupMemoryCache();

            return alerts;
        }

        /// <summary>
        /// Writes a <c>{lookupName}.localized.json</c> file per configured facet field when
        /// <see cref="MultilingualSearchOptions.Enabled"/> and a non-default
        /// <see cref="IJobLookupTranslator"/> are registered. No-op otherwise.
        /// </summary>
        private async Task<List<AlertModel>> GenerateLocalizedLookupsAsync(
            string lookUpFolder,
            IReadOnlyList<AzureJob> jobs,
            HashSet<string> contractTypes,
            HashSet<string> employmentTypes,
            HashSet<string> workPatterns,
            HashSet<string> companies,
            HashSet<string> experienceLevels,
            HashSet<string> divisions,
            HashSet<string> countries,
            HashSet<string> regions,
            HashSet<string> cities,
            HashSet<string> teams,
            HashSet<string> subTeams,
            CancellationToken cancellationToken)
        {
            var alerts = new List<AlertModel>();

            var settings = multilingualOptions.Value;
            if (settings is null || !settings.Enabled)
            {
                return alerts;
            }

            if (settings.SupportedCultures.Length == 0 || settings.LocalizedFacetFields.Length == 0)
            {
                return alerts;
            }

            var sources = new Dictionary<string, IEnumerable<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["contractTypes"] = contractTypes,
                ["employmentTypes"] = employmentTypes,
                ["workPatterns"] = workPatterns,
                ["companies"] = companies,
                ["experienceLevels"] = experienceLevels,
                ["divisions"] = divisions,
                ["countries"] = countries,
                ["regions"] = regions,
                ["cities"] = cities,
                ["teams"] = teams,
                ["subTeams"] = subTeams
            };

            foreach (var lookupName in settings.LocalizedFacetFields)
            {
                if (string.IsNullOrWhiteSpace(lookupName) ||
                    !sources.TryGetValue(lookupName, out var values) ||
                    !LocalizableLookupFields.TryGetValue(lookupName, out var fieldName))
                {
                    continue;
                }

                var options = new List<LocalizedLookupOption>();

                foreach (var value in values.Where(v => !string.IsNullOrWhiteSpace(v)))
                {
                    var labels = GetEmbeddedLookupLabels(jobs, lookupName, fieldName, value, settings.SupportedCultures);

                    if (lookupTranslator is not NullJobLookupTranslator)
                    {
                        var missingCultures = settings.SupportedCultures
                            .Where(culture => !labels.ContainsKey(culture))
                            .ToArray();

                        if (missingCultures.Length > 0)
                        {
                            var translated = await lookupTranslator.TranslateLabelsAsync(fieldName, value, missingCultures, cancellationToken);
                            foreach (var (culture, label) in translated)
                            {
                                if (!string.IsNullOrWhiteSpace(label))
                                {
                                    labels.TryAdd(culture, label);
                                }
                            }
                        }
                    }

                    options.Add(new LocalizedLookupOption
                    {
                        Value = value,
                        Label = value,
                        Labels = labels.ToDictionary(kvp => kvp.Key, kvp => kvp.Value, StringComparer.OrdinalIgnoreCase)
                    });
                }

                if (options.Count > 0)
                {
                    var alert = await WriteListAsJsonAsync(lookUpFolder, lookupName + ".localized.json", options.OrderBy(o => o.Value), cancellationToken);
                    alerts.Add(alert);
                }
            }

            return alerts;
        }

        private static Dictionary<string, string> GetEmbeddedLookupLabels(
            IReadOnlyList<AzureJob> jobs,
            string lookupName,
            string fieldName,
            string value,
            string[] supportedCultures)
        {
            var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var culture in supportedCultures.Where(static c => !string.IsNullOrWhiteSpace(c)))
            {
                var normalizedCulture = NormalizeCulture(culture);
                var label = lookupName switch
                {
                    "teams" => FindTeamLabel(jobs, value, normalizedCulture, static localization => localization.Name),
                    "subTeams" => FindTeamLabel(jobs, value, normalizedCulture, static localization => localization.SubTeam),
                    "countries" => FindLocationLabel(jobs, value, normalizedCulture, static localization => localization.Country),
                    "regions" => FindLocationLabel(jobs, value, normalizedCulture, static localization => localization.Region),
                    "cities" => FindLocationLabel(jobs, value, normalizedCulture, static localization => localization.City),
                    _ => FindLocalizedFieldLabel(jobs, fieldName, value, normalizedCulture)
                };

                if (!string.IsNullOrWhiteSpace(label))
                {
                    labels.TryAdd(normalizedCulture, label);
                }
            }

            return labels;
        }

        private static string? FindLocalizedFieldLabel(IReadOnlyList<AzureJob> jobs, string fieldName, string value, string culture)
        {
            foreach (var job in jobs)
            {
                if (!CanonicalFieldMatches(job, fieldName, value) || job.LocalizedFields.Length == 0)
                {
                    continue;
                }

                var match = job.LocalizedFields.FirstOrDefault(entry =>
                    string.Equals(entry.Field, fieldName, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(NormalizeCulture(entry.Culture), culture, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(entry.Value));

                if (match is not null)
                {
                    return match.Value;
                }
            }

            return null;
        }

        private static string? FindTeamLabel(
            IReadOnlyList<AzureJob> jobs,
            string value,
            string culture,
            Func<AzureJobTeamLocalization, string?> selector)
        {
            foreach (var team in jobs.SelectMany(static job => job.Teams))
            {
                if (!string.Equals(team.Name, value, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(team.SubTeam, value, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var match = team.Localizations.FirstOrDefault(localization =>
                    string.Equals(NormalizeCulture(localization.Culture), culture, StringComparison.OrdinalIgnoreCase));

                var label = match is not null ? selector(match) : null;
                if (!string.IsNullOrWhiteSpace(label))
                {
                    return label;
                }
            }

            return null;
        }

        private static string? FindLocationLabel(
            IReadOnlyList<AzureJob> jobs,
            string value,
            string culture,
            Func<AzureJobLocationLocalization, string?> selector)
        {
            foreach (var location in jobs.SelectMany(static job => job.Locations))
            {
                if (!string.Equals(location.Country, value, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(location.Region, value, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(location.City, value, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var match = location.Localizations.FirstOrDefault(localization =>
                    string.Equals(NormalizeCulture(localization.Culture), culture, StringComparison.OrdinalIgnoreCase));

                var label = match is not null ? selector(match) : null;
                if (!string.IsNullOrWhiteSpace(label))
                {
                    return label;
                }
            }

            return null;
        }

        private static bool CanonicalFieldMatches(AzureJob job, string fieldName, string value)
        {
            var candidate = fieldName switch
            {
                nameof(AzureJob.ContractType) => job.ContractType,
                nameof(AzureJob.EmploymentType) => job.EmploymentType,
                nameof(AzureJob.WorkPattern) => job.WorkPattern,
                nameof(AzureJob.Company) => job.Company,
                nameof(AzureJob.ExperienceLevel) => job.ExperienceLevel,
                nameof(AzureJob.Division) => job.Division,
                _ => null
            };

            return string.Equals(candidate, value, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeCulture(string culture)
        {
            return culture.Trim()
                .Replace('_', '-')
                .Split('-', StringSplitOptions.RemoveEmptyEntries)[0]
                .ToLowerInvariant();
        }
    }
}
