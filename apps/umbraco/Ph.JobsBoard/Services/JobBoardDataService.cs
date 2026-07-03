using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.Import.Core;
using Ph.Import.Core.Localization;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Cache;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Provides job board related data (teams, locations, contract types, etc.) by reading JSON files from disk and caching the results.
    /// </summary>
    public sealed class JobBoardDataService : IJobBoardDataService
    {
        #region Private Fields

        private JobBoard? _jobsBoardRoot;

        private readonly IAppPolicyCache cache;
        private readonly IJobBoardSiteService jobBoardSiteService;
        private readonly ILogger logger;
        private readonly IOptions<ImportConfig> importConfig;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly ILookupLabelResolver lookupLabelResolver;

        private static readonly Dictionary<string, int> OrderByValues = new()
        {
            { "Best Match", 0 },
            { "Recently Added", 1 }
        };

        private static readonly Dictionary<string, int> OrderByValuesWithDistance = new()
        {
            { "Best Match", 0 },
            { "Recently Added", 1 },
            { "Distance From You", 4 }
        };

        #endregion Private Fields

        /// <summary>
        /// Initializes a new instance of the <see cref="JobBoardDataService"/> class.
        /// </summary>
        public JobBoardDataService(IJobBoardSiteService jobBoardSiteService, AppCaches caches, ILogger<JobBoardDataService> logger, IOptions<ImportConfig> importConfig, IWebHostEnvironment webHostEnvironment, ILookupLabelResolver lookupLabelResolver)
        {
            ArgumentNullException.ThrowIfNull(caches);
            this.cache = caches.RuntimeCache;
            this.jobBoardSiteService = jobBoardSiteService ?? throw new ArgumentNullException(nameof(jobBoardSiteService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.importConfig = importConfig ?? throw new ArgumentNullException(nameof(importConfig));
            this.webHostEnvironment = webHostEnvironment ?? throw new ArgumentNullException(nameof(webHostEnvironment));
            this.lookupLabelResolver = lookupLabelResolver ?? throw new ArgumentNullException(nameof(lookupLabelResolver));
        }

        /// <summary>
        /// Gets the root job board node.
        /// </summary>
        public JobBoard? JobsBoardRoot => _jobsBoardRoot ??= jobBoardSiteService.GetJobsBoard();

        /// <summary>
        /// Gets all countries.
        /// </summary>
        public IEnumerable<string> GetCountries(string? culture = null) => GetCachedList("AllCountries", "countries.json", order: false, culture).WhereNotNull();

        /// <summary>
        /// Gets all regions with an optional filter by parent country.
        /// </summary>
        public IEnumerable<string> GetRegions(string? culture = null, IEnumerable<string>? countries = null)
        {
            if (countries?.Any() == true)
            {
                // Retrieve regions mapped from the provided countries.
                return GetMappedItems("Country.Regions", "countryRegion.json", countries, culture);
            }
            return GetCachedList("AllRegions", "regions.json", order: true, culture);
        }

        /// <summary>
        /// Gets all job locations (cities) with an optional filter by region and country.
        /// </summary>
        public IEnumerable<string> GetLocations(string? culture = null, IEnumerable<string>? regions = null, IEnumerable<string>? countries = null)
        {
            // This ensures we enter the block even if regions is null (the default)
            if (countries?.Any() == true && (regions == null || !regions.Any()))
            {
                // Try to derive regions from the country mapping
                regions = GetMappedItems("Country.Regions", "countryRegion.json", countries, culture);
            }

            IEnumerable<string> cities = [];

            // Now 'regions' is definitely not null (it's either a list of regions or empty)
            if (regions?.Any() == true)
            {
                // If we found regions, get cities for those regions
                cities = GetMappedItems("Region.Cities", "regionCity.json", regions, culture);
            }
            else if (countries?.Any() == true)
            {
                // Fallback: If no regions were found (or file missing), get cities directly for the country
                cities = GetMappedItems("Country.Cities", "countryCity.json", countries, culture);
            }

            // If we found specific cities, return them. Otherwise return ALL cities (fallback).
            return cities.Any() ? cities : GetCachedList("AllCities", "cities.json", order: true, culture);
        }

        /// <summary>
        /// Gets all location identifiers as a dictionary. The key is the city and the value is the identifier.
        /// Used by the <see cref="DataSources.AtsLocationDataSource"/>.
        /// </summary>
        public Dictionary<string, string> GetIdentifiers(string? culture = null) =>
            GetCachedContent("LocationIdentifiers", () => GetContentFromFile<Dictionary<string, string>>("identifiers.json"), culture)
            ?? [];

        /// <summary>
        /// Gets all teams (job categories).
        /// </summary>
        public IEnumerable<string> GetTeams(string? culture = null) => GetCachedList("AllTeams", "teams.json", order: true, culture);

        /// <summary>
        /// Gets all sub-teams optionally filtered by parent team(s).
        /// </summary>
        public IEnumerable<string> GetSubTeams(string? culture = null, IEnumerable<string>? teams = null)
        {
            if (teams?.Any() == true)
            {
                return GetMappedItems("Team.SubTeams", "teamSubTeam.json", teams, culture);
            }

            return GetCachedList("AllSubTeams", "subTeams.json", order: true, culture);
        }

        /// <summary>
        /// Gets all contract types (e.g. full time, part time).
        /// </summary>
        public IEnumerable<string> GetContractTypes(string? culture = null) => GetCachedList("AllContractTypes", "contractTypes.json", order: true, culture);

        /// <summary>
        /// Gets all working patterns (e.g. hybrid, remote).
        /// </summary>
        public IEnumerable<string> GetWorkPatterns(string? culture = null) => GetCachedList("AllWorkPatterns", "workPatterns.json", order: true, culture);

        /// <summary>
        /// Gets all companies/brands (if present).
        /// </summary>
        public IEnumerable<string> GetCompanies(string? culture = null) => GetCachedList("AllCompanies", "companies.json", order: true, culture);

        /// <summary>
        /// Gets all experience levels (if present)
        /// </summary>
        public IEnumerable<string> GetExperienceLevels(string? culture = null) => GetCachedList("AllExperienceLevels", "experienceLevels.json", order: true, culture);

        /// <summary>
        /// Gets all employment types
        /// </summary>
        public IEnumerable<string> GetEmploymentTypes(string? culture = null) => GetCachedList("AllEmploymentTypes", "employmentTypes.json", order: true, culture);

        /// <summary>
        /// Gets all divisions
        /// </summary>
        public IEnumerable<string> GetDivisions(string? culture = null) => GetCachedList("AllDivisions", "divisions.json", order: true, culture);

        /// <summary>
        /// Reads the optional <c>{lookupName}.localized.json</c> file emitted by the
        /// multilingual lookup pipeline. Returns an empty list when the file is missing.
        /// </summary>
        public IReadOnlyList<LocalizedLookupOption> GetLocalizedOptions(string lookupName)
        {
            if (string.IsNullOrWhiteSpace(lookupName))
            {
                return [];
            }

            var fileName = lookupName + ".localized.json";
            var cacheKey = "Localized." + lookupName;

            return GetCachedContent(
                cacheKey,
                () => GetContentFromFile<List<LocalizedLookupOption>>(fileName) as IReadOnlyList<LocalizedLookupOption>)
                ?? [];
        }

        /// <summary>
        /// Gets all the lookup values for the dropdowns in the job search.
        /// </summary>
        /// <param name="criteria">The current search criteria.</param>
        /// <param name="culture">The culture identifier.</param>
        /// <returns>The lookup values.</returns>
        public JobSearchLookUps GetJobSearchLookUps(JobSearchCriteria criteria, string? culture = null)
        {
            return new JobSearchLookUps
            {
                Locations = GetLocations(culture, regions: criteria.Region, countries: criteria.Country),
                LocationLabels = GetLabelMap("cities", culture),
                Regions = GetRegions(culture, countries: criteria.Country),
                RegionLabels = GetLabelMap("regions", culture),
                Countries = GetCountries(culture),
                CountryLabels = GetLabelMap("countries", culture),
                Teams = GetTeams(culture),
                TeamLabels = GetLabelMap("teams", culture),
                SubTeams = GetSubTeams(culture),
                SubTeamLabels = GetLabelMap("subTeams", culture),
                ContractTypes = GetContractTypes(culture),
                ContractTypeLabels = GetLabelMap("contractTypes", culture),
                WorkPatterns = GetWorkPatterns(culture),
                WorkPatternLabels = GetLabelMap("workPatterns", culture),
                Companies = GetCompanies(culture),
                CompanyLabels = GetLabelMap("companies", culture),
                ExperienceLevels = GetExperienceLevels(culture),
                ExperienceLevelLabels = GetLabelMap("experienceLevels", culture),
                EmploymentTypes = GetEmploymentTypes(culture),
                EmploymentTypeLabels = GetLabelMap("employmentTypes", culture),
                Divisions = GetDivisions(culture),
                DivisionLabels = GetLabelMap("divisions", culture),
                CountryToRegionMapping = GetContentFromFile<Dictionary<string, List<string>>>("countryRegion.json"),
                CountryToCityMapping = GetContentFromFile<Dictionary<string, List<string>>>("countryCity.json"),
                RegionToCityMapping = GetContentFromFile<Dictionary<string, List<string>>>("regionCity.json"),
                TeamToSubTeamMappings = GetContentFromFile<Dictionary<string, List<string>>>("teamSubTeam.json"),
                OrderByValues = criteria.LatitudeLongitude != null ? OrderByValuesWithDistance : OrderByValues
            };
        }

        private Dictionary<string, string> GetLabelMap(string lookupName, string? culture)
        {
            return GetLocalizedOptions(lookupName)
                .Where(option => !string.IsNullOrWhiteSpace(option.Value))
                .GroupBy(option => option.Value, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => lookupLabelResolver.Resolve(group.First(), culture),
                    StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Maps a parent–child association between items (e.g. countries to regions).
        /// </summary>
        /// <param name="mapping">The parent–child mapping.</param>
        /// <param name="items">The parent items to retrieve children for.</param>
        /// <returns>A sorted list of child items or an empty list if none found.</returns>
        private static IEnumerable<string> GetItemsFromMapping(Dictionary<string, List<string>>? mapping, IEnumerable<string> items)
        {
            if (mapping == null || mapping.Count == 0)
            {
                return [];
            }

            return items.SelectMany(item => mapping.TryGetValue(item, out var mappedItems) ? mappedItems : Enumerable.Empty<string>()).OrderBy(x => x);
        }

        /// <summary>
        /// Retrieves mapped items based on a parent–child mapping JSON file.
        /// </summary>
        /// <param name="cacheKey">The unique cache key for the mapping</param>
        /// <param name="mappingFileName">The JSON file containing the mapping</param>
        /// <param name="filterItems">The parent items to filter by</param>
        /// <param name="culture">The culture identifier</param>
        /// <returns>A sorted list of mapped items or an empty list if none found</returns>
        private IEnumerable<string> GetMappedItems(string cacheKey, string mappingFileName, IEnumerable<string> filterItems, string? culture = null)
        {
            var mapping = GetCachedContent(cacheKey, () => GetContentFromFile<Dictionary<string, List<string>>>(mappingFileName), culture);
            return GetItemsFromMapping(mapping, filterItems) ?? [];
        }

        /// <summary>
        /// Retrieves and optionally orders a list of strings from a cached JSON file.
        /// </summary>
        /// <param name="cacheKey">The unique cache key</param>
        /// <param name="fileName">The JSON file name</param>
        /// <param name="order">Determines if the list should be ordered (default)</param>
        /// <param name="culture">The culture identifier.</param>
        /// <returns>A sorted list of strings or an empty list if not found.</returns>
        private IEnumerable<string> GetCachedList(string cacheKey, string fileName, bool order = true, string? culture = null)
        {
            return GetCachedContent(cacheKey, () =>
            {
                var data = GetContentFromFile<IEnumerable<string>>(fileName);
                return order && data != null ? data.OrderBy(x => x) : data;
            }, culture) ?? [];
        }

        /// <summary>
        /// Retrieves cached content from the Umbraco runtime cache.
        /// </summary>
        /// <typeparam name="T">The type of the content.</typeparam>
        /// <param name="cacheKey">The unique cache key (which is appended to the global key)</param>
        /// <param name="query">The function to retrieve data if it's NOT cached.</param>
        /// <param name="culture">The culture identifier (appended to the cache key for uniqueness).</param>
        /// <returns>The cached content or nullable default if an error occurs.</returns>
        private T? GetCachedContent<T>(string cacheKey, Func<T> query, string? culture = null)
        {
            if (culture != null)
            {
                cacheKey += "." + culture;
            }
            cacheKey = importConfig.Value.LookupCacheKeyPrefix + cacheKey;

            try
            {
                return cache.GetCacheItem<T>(cacheKey, query, TimeSpan.FromMinutes(30));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting job data {Type} for key {CacheKey}", typeof(T), cacheKey);
                return default;
            }
        }

        /// <summary>
        /// Reads and deserializes JSON content from a file (to populate the lookups)
        /// </summary>
        /// <typeparam name="T">The expected type of the deserialized object.</typeparam>
        /// <param name="fileName">The filename containing the JSON data (located in the configured <see cref="ImportConfig.LookUpDirectory"/> directory).</param>
        /// <returns>The deserialized object or default if an error occurs.</returns>
        private T? GetContentFromFile<T>(string fileName) where T : class
        {
            try
            {
                var lookupsPath = webHostEnvironment.MapPathPhDataRoot(Path.Combine(importConfig.Value.LookUpDirectory, fileName));

                if (!File.Exists(lookupsPath))
                {
                    return default;
                }

                var json = File.ReadAllText(lookupsPath);
                return JsonSerializer.Deserialize<T>(json);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading lookup content {Type} from file {FileName}", typeof(T), fileName);
                return default;
            }
        }
    }
}
