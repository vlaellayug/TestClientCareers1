using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Microsoft.Extensions.Options;
using Ph.Azure.Search;
using Ph.Azure.Search.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Facets;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Logging;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Used to search jobs in Azure Search Index
    /// </summary>
    public sealed class AzureJobSearchService : IJobSearchService<AzureJobResult>
    {
        private readonly IAzureSearchService azureSearchService;
        private readonly IProfiler profiler;
        private readonly IOptions<AzureSearchConfig> searchConfig;
        private readonly AzureJobSearchQueryBuilder queryBuilder;

        /// <summary>
        /// Get the default culture code
        /// </summary>
        public const string DefaultCulture = "en-US";

        public AzureJobSearchService(IAzureSearchService azureSearchService, IProfiler profiler, IOptions<AzureSearchConfig> searchConfig, AzureJobSearchQueryBuilder queryBuilder)
        {
            this.azureSearchService = azureSearchService ?? throw new ArgumentNullException(nameof(azureSearchService));
            this.profiler = profiler;
            this.searchConfig = searchConfig;
            this.queryBuilder = queryBuilder;
        }

        public async Task<IJobSearchResponse<AzureJobResult>> SearchJobsAsync(JobSearchCriteria criteria, string? culture = null, bool useCache = false, bool disableSettingOfSession = false, bool includeFacets = false, CancellationToken ct = default)
        {
            using (profiler.Step("Search Jobs"))
            {
                var options = queryBuilder.BuildOptions(criteria, culture, includeFacets);

                var searchTerm = ImproveSearchTerm(criteria.SearchTerm);

                var searchResults = await azureSearchService.SearchAsync<AzureJobResult>(searchTerm, options, useCache, spellCheck: searchConfig.Value.EnableSpellCheck, cancellationToken: ct);

                var response = ProcessResponse(criteria, options, searchResults, culture, includeFacets, cancellationToken: ct);

                // Localisation of result fields (Title, Description, etc.) is now applied by IJobResultLocalizer
                // in the calling layer (Content API / mapper services). The search service remains
                // culture-agnostic for display.

                return await response;
            }
        }

        /// <summary>
        /// Common response processing for the sync and async searches
        /// </summary>
        private static Task<AzureJobSearchResponse> ProcessResponse(JobSearchCriteria criteria, SearchOptions options, SearchResults<AzureJobResult> searchResults, string? culture, bool includeFacets, CancellationToken cancellationToken = default)
        {
            var response = new AzureJobSearchResponse(criteria, searchResults);

            cancellationToken.ThrowIfCancellationRequested();

            if (criteria.DebugMode)
            {
                response.DebugInfo = DebugHelper.BuildDebugOptions(criteria, options, searchResults.TotalCount, culture);
            }

            // Extract facets from search results if requested
            if (includeFacets && searchResults.Facets != null)
            {
                response.Facets = ExtractFacetsFromSearchResults(searchResults);
            }

            return Task.FromResult(response);
        }

        /// <summary>
        /// Improves the search query. Currently I find adding the search term and then the search term in quotes returns better results.
        /// </summary>
        /// <param name="search">The search term</param>
        /// <returns>An improved(?) search term</returns>
        private static string ImproveSearchTerm(string? search)
        {
            if (string.IsNullOrWhiteSpace(search))
            {
                return string.Empty;
            }

            if (search.IndexOf('"') > -1)
            {
                return search; // already has a quote
            }

            return search + " \"" + search + "\"";
        }

        /// <summary>
        /// Extracts facets from Azure Search results into JobSearchFacets model
        /// </summary>
        private static JobSearchFacets ExtractFacetsFromSearchResults(SearchResults<AzureJobResult> searchResults)
        {
            var facets = new JobSearchFacets();

            if (searchResults.Facets == null)
            {
                return facets;
            }

            // Extract simple facets
            if (searchResults.Facets.TryGetValue(nameof(AzureJobResult.ContractType), out var contractTypeFacet))
            {
                facets.ContractTypes = contractTypeFacet.Select(f => new FacetValueCount { Value = f.Value.ToString() ?? string.Empty, Count = f.Count ?? 0 }).ToList();
            }

            if (searchResults.Facets.TryGetValue(nameof(AzureJobResult.EmploymentType), out var employmentTypeFacet))
            {
                facets.EmploymentTypes = employmentTypeFacet.Select(f => new FacetValueCount { Value = f.Value.ToString() ?? string.Empty, Count = f.Count ?? 0 }).ToList();
            }

            if (searchResults.Facets.TryGetValue(nameof(AzureJobResult.WorkPattern), out var workPatternFacet))
            {
                facets.WorkPatterns = workPatternFacet.Select(f => new FacetValueCount { Value = f.Value.ToString() ?? string.Empty, Count = f.Count ?? 0 }).ToList();
            }

            if (searchResults.Facets.TryGetValue(nameof(AzureJobResult.Company), out var companyFacet))
            {
                facets.Companies = companyFacet.Select(f => new FacetValueCount { Value = f.Value.ToString() ?? string.Empty, Count = f.Count ?? 0 }).ToList();
            }

            if (searchResults.Facets.TryGetValue(nameof(AzureJobResult.ExperienceLevel), out var experienceLevelFacet))
            {
                facets.ExperienceLevels = experienceLevelFacet.Select(f => new FacetValueCount { Value = f.Value.ToString() ?? string.Empty, Count = f.Count ?? 0 }).ToList();
            }

            if (searchResults.Facets.TryGetValue(nameof(AzureJobResult.Division), out var divisionFacet))
            {
                facets.Divisions = divisionFacet.Select(f => new FacetValueCount { Value = f.Value.ToString() ?? string.Empty, Count = f.Count ?? 0 }).ToList();
            }

            // Extract location facets (nested fields)
            if (searchResults.Facets.TryGetValue($"{nameof(AzureJobResult.Locations)}/{nameof(AzureJobLocation.City)}", out var cityFacet))
            {
                facets.Locations = cityFacet.Select(f => new FacetValueCount { Value = f.Value.ToString() ?? string.Empty, Count = f.Count ?? 0 }).ToList();
            }

            if (searchResults.Facets.TryGetValue($"{nameof(AzureJobResult.Locations)}/{nameof(AzureJobLocation.Region)}", out var regionFacet))
            {
                facets.Regions = regionFacet.Select(f => new FacetValueCount { Value = f.Value.ToString() ?? string.Empty, Count = f.Count ?? 0 }).ToList();
            }

            if (searchResults.Facets.TryGetValue($"{nameof(AzureJobResult.Locations)}/{nameof(AzureJobLocation.Country)}", out var countryFacet))
            {
                facets.Countries = countryFacet.Select(f => new FacetValueCount { Value = f.Value.ToString() ?? string.Empty, Count = f.Count ?? 0 }).ToList();
            }

            // Extract team facets (nested fields)
            if (searchResults.Facets.TryGetValue($"{nameof(AzureJobResult.Teams)}/{nameof(AzureJobTeam.Name)}", out var teamsFacet))
            {
                facets.Teams = teamsFacet.Select(f => new FacetValueCount { Value = f.Value.ToString() ?? string.Empty, Count = f.Count ?? 0 }).ToList();
            }

            if (searchResults.Facets.TryGetValue($"{nameof(AzureJobResult.Teams)}/{nameof(AzureJobTeam.SubTeam)}", out var subTeamsFacet))
            {
                facets.SubTeams = subTeamsFacet.Select(f => new FacetValueCount { Value = f.Value.ToString() ?? string.Empty, Count = f.Count ?? 0 }).ToList();
            }

            return facets;
        }
    }
}
