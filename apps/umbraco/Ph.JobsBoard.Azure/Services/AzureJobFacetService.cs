using Azure.Search.Documents.Models;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Extensions;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Api.Configuration;
using Ph.JobsBoard.Facets;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Cache;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Service for retrieving job filter facets from Azure Search with caching.
    /// </summary>
    public class AzureJobFacetService : IJobFacetService
    {
        private const string NoCultureKey = "default";
        private const string NoFilterKey = "nofilter";

        private readonly IAzureSearchService azureSearchService;
        private readonly IJobBoardDataService jobBoardDataService;
        private readonly AppCaches appCaches;

        public AzureJobFacetService(IAzureSearchService azureSearchService, IJobBoardDataService jobBoardDataService, AppCaches appCaches)
        {
            ArgumentNullException.ThrowIfNull(azureSearchService);
            ArgumentNullException.ThrowIfNull(jobBoardDataService);
            ArgumentNullException.ThrowIfNull(appCaches);

            this.azureSearchService = azureSearchService;
            this.jobBoardDataService = jobBoardDataService;
            this.appCaches = appCaches;
        }

        /// <summary>
        /// Gets the available job search facets, optionally filtered by the supplied Azure Search filter.
        /// </summary>
        /// <param name="filter">
        /// The Azure Search filter to apply when retrieving refined facet counts.
        /// </param>
        /// <param name="culture">
        /// The culture used when loading lookup mappings.
        /// </param>
        /// <param name="useCache">
        /// <see langword="true" /> to use the runtime cache; otherwise, facets are fetched directly from Azure Search.
        /// </param>
        /// <param name="cancellationToken">
        /// A token that can be used to cancel the operation.
        /// </param>
        /// <returns>
        /// A <see cref="JobSearchFacets" /> instance containing the available facet values and lookup mappings.
        /// </returns>
        public async Task<JobSearchFacets> GetJobFacetsAsync(string? filter = null, string? culture = null, bool useCache = true, CancellationToken cancellationToken = default)
        {
            // If cache is disabled, fetch directly from Azure
            if (!useCache)
            {
                return await FetchFacetsFromAzureAsync(filter, culture, cancellationToken);
            }

            // Create cache key including filter hash for refined facets
            var cacheKey = BuildCacheKey(filter, culture);

            return await appCaches.RuntimeCache.GetCacheItemAsync(cacheKey,
                async () => await FetchFacetsFromAzureAsync(filter, culture, CancellationToken.None),
                minutes: 2);
        }

        /// <summary>
        /// Fetches facet data from Azure Search and enriches it with lookup mappings.
        /// </summary>
        /// <param name="filter">
        /// The Azure Search filter to apply when requesting facet data.
        /// </param>
        /// <param name="culture">
        /// The culture used when loading lookup mappings.
        /// </param>
        /// <param name="cancellationToken">
        /// A token that can be used to cancel the operation.
        /// </param>
        /// <returns>
        /// A populated <see cref="JobSearchFacets" /> instance.
        /// </returns>
        private async Task<JobSearchFacets> FetchFacetsFromAzureAsync(string? filter, string? culture, CancellationToken cancellationToken)
        {
            // Get facet fields to query
            var facetFields = FacetFieldMapping.GetFacetableFields();

            // Note: We don't filter facets by culture because culture is stored in the nested Urls array
            // and Azure Search doesn't support filtering on nested complex types for facets.
            // The facets represent all available jobs across all cultures.
            // However, we do pass the filter parameter to get refined facets based on current search criteria.

            // Get facets from Azure Search with optional filter
            var azureFacets = await azureSearchService.GetFacetsAsync(facetFields, filter: filter, cancellationToken);

            // Get mappings from lookup service
            var lookups = jobBoardDataService.GetJobSearchLookUps(JobSearchCriteria.Empty, culture);

            // Convert Azure facets to our model
            var facets = new JobSearchFacets
            {
                Teams = ExtractNestedFacetValues(azureFacets, nameof(AzureJobResult.Teams), nameof(AzureJobTeam.Name)),
                SubTeams = ExtractNestedFacetValues(azureFacets, nameof(AzureJobResult.Teams), nameof(AzureJobTeam.SubTeam)),
                EmploymentTypes = ExtractFacetValues(azureFacets, nameof(AzureJobResult.EmploymentType)),
                WorkPatterns = ExtractFacetValues(azureFacets, nameof(AzureJobResult.WorkPattern)),
                Companies = ExtractFacetValues(azureFacets, nameof(AzureJobResult.Company)),
                Countries = ExtractNestedFacetValues(azureFacets, nameof(AzureJobResult.Locations), nameof(AzureJobLocation.Country)),
                Regions = ExtractNestedFacetValues(azureFacets, nameof(AzureJobResult.Locations), nameof(AzureJobLocation.Region)),
                Locations = ExtractNestedFacetValues(azureFacets, nameof(AzureJobResult.Locations), nameof(AzureJobLocation.City)),
                ContractTypes = ExtractFacetValues(azureFacets, nameof(AzureJobResult.ContractType)),
                ExperienceLevels = ExtractFacetValues(azureFacets, nameof(AzureJobResult.ExperienceLevel)),

                // Keep the mappings from lookup service
                CountryToRegionMapping = lookups.CountryToRegionMapping,
                CountryToCityMapping = lookups.CountryToCityMapping,
                RegionToCityMapping = lookups.RegionToCityMapping,
                TeamToSubTeamMappings = lookups.TeamToSubTeamMappings
            };

            return facets;
        }

        /// <summary>
        /// Builds a stable cache key from the supplied filter and culture values.
        /// </summary>
        /// <param name="filter">
        /// The Azure Search filter used to refine facet counts.
        /// </param>
        /// <param name="culture">
        /// The culture associated with the lookup mappings.
        /// </param>
        /// <returns>
        /// A normalized cache key suitable for use with the runtime cache.
        /// </returns>
        private static string BuildCacheKey(string? filter, string? culture)
        {
            var normalizedCulture = NormalizeCulture(culture);
            var normalizedFilter = NormalizeFilter(filter);

            return normalizedFilter.Length == 0
                ? $"JobFacets_{normalizedCulture}_{NoFilterKey}"
                : $"JobFacets_{normalizedCulture}_{normalizedFilter}";
        }

        /// <summary>
        /// Normalizes a culture value for use in cache keys.
        /// </summary>
        /// <param name="culture">
        /// The culture value to normalize.
        /// </param>
        /// <returns>
        /// The trimmed, lower-cased culture value, or <c>default</c> when no culture is supplied.
        /// </returns>
        private static string NormalizeCulture(string? culture)
        {
            return string.IsNullOrWhiteSpace(culture)
                ? NoCultureKey
                : culture.Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Normalizes a filter string for use in cache keys.
        /// </summary>
        /// <param name="filter">
        /// The filter value to normalize.
        /// </param>
        /// <returns>
        /// The trimmed filter string, or an empty string when no filter is supplied.
        /// </returns>
        private static string NormalizeFilter(string? filter)
        {
            if (string.IsNullOrWhiteSpace(filter))
            {
                return string.Empty;
            }

            return filter.Trim();
        }

        /// <summary>
        /// Extracts facet values for a top-level field from the Azure Search facet response.
        /// </summary>
        /// <param name="azureFacets">
        /// The facet dictionary returned by Azure Search.
        /// </param>
        /// <param name="fieldName">
        /// The name of the field to extract.
        /// </param>
        /// <returns>
        /// A list of facet values and counts for the requested field.
        /// </returns>
        private static List<FacetValueCount> ExtractFacetValues(IDictionary<string, IList<FacetResult>> azureFacets, string fieldName)
        {
            if (!azureFacets.TryGetValue(fieldName, out var facetResults))
            {
                return [];
            }

            return facetResults
                .Select(f => new FacetValueCount
                {
                    Value = f.Value?.ToString() ?? string.Empty,
                    Count = f.Count ?? 0
                })
                .Where(f => !string.IsNullOrEmpty(f.Value))
                .ToList();
        }

        /// <summary>
        /// Extracts facet values for a nested field from the Azure Search facet response.
        /// </summary>
        /// <param name="azureFacets">
        /// The facet dictionary returned by Azure Search.
        /// </param>
        /// <param name="parentField">
        /// The parent complex field name.
        /// </param>
        /// <param name="childField">
        /// The child field name within the complex field.
        /// </param>
        /// <returns>
        /// A list of facet values and counts for the requested nested field.
        /// </returns>
        private static List<FacetValueCount> ExtractNestedFacetValues(IDictionary<string, IList<FacetResult>> azureFacets, string parentField, string childField)
        {
            var facetKey = $"{parentField}/{childField}";
            return ExtractFacetValues(azureFacets, facetKey);
        }
    }
}
