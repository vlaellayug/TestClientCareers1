using System.Globalization;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Microsoft.Extensions.Options;
using Ph.Azure.Search;
using Ph.Azure.Search.Extensions;
using Ph.Azure.Search.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Api.Configuration;
using Ph.JobsBoard.Search;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Used to constrct Azure Search job search queries
    /// </summary>
    public sealed class AzureJobSearchQueryBuilder
    {
        private readonly IOptions<AzureSearchConfig> searchConfig;
        private readonly IOptions<MultilingualSearchOptions> multilingualOptions;
        private readonly ISearchFilterBuilder filterBuilder;

        public AzureJobSearchQueryBuilder(IOptions<AzureSearchConfig> searchConfig, IOptions<MultilingualSearchOptions> multilingualOptions, ISearchFilterBuilder filterBuilder)
        {
            this.searchConfig = searchConfig;
            this.multilingualOptions = multilingualOptions;
            this.filterBuilder = filterBuilder;
        }

        /// <summary>
        /// Constructs the search options
        /// </summary>
        /// <param name="criteria">The job search criteria</param>
        /// <param name="culture">The optional culture</param>
        /// <param name="includeFacets">Whether to include facets in the results</param>
        /// <returns>Constructed SearchOptions that can be passed to the search service</returns>
        public SearchOptions BuildOptions(JobSearchCriteria criteria, string? culture = null, bool includeFacets = false)
        {
            if (criteria.CurrentPage < 1)
            {
                criteria.CurrentPage = 1;
            }

            var options = new SearchOptions
            {
                QueryType = SearchQueryType.Simple,
                IncludeTotalCount = true,
                Size = criteria.PageSize,
                Skip = (criteria.CurrentPage - 1) * criteria.PageSize
            };

            // This limits what fields are populated in the response, so just select what you need to display in the search results.
            // By default we set the list in the model so we have all the fields in one place
            foreach (var field in AzureJobResult.FieldNames)
            {
                options.Select.Add(field);
            }

            // Multilingual: include the LocalizedFields collection plus any per-site suffixed fields
            // declared in MultilingualSearchOptions.LocalizedDisplayFields. UseCultureSpecificFields is
            // kept as a back-compat alias that turns on the suffix-only flow with the legacy field pair.
            var multilingual = multilingualOptions.Value;
            var legacyCultureFields = searchConfig.Value.UseCultureSpecificFields;
            var hasCulture = !string.IsNullOrEmpty(culture) && culture != AzureJobSearchService.DefaultCulture;

            if (hasCulture && (multilingual.Enabled || legacyCultureFields))
            {
                if (multilingual.Enabled)
                {
                    options.Select.Add(nameof(AzureJobResult.LocalizedFields));

                    foreach (var localizedField in multilingual.LocalizedDisplayFields)
                    {
                        if (string.IsNullOrWhiteSpace(localizedField))
                        {
                            continue;
                        }

                        var cultureField = AzureJobCultureExtensions.GetCultureSearchField(localizedField, culture);
                        if (FieldExistsOnIndexModel(cultureField))
                        {
                            options.Select.Add(cultureField);
                        }
                    }
                }
                else if (legacyCultureFields)
                {
                    options.Select.Add(AzureJobCultureExtensions.GetCultureSearchField(nameof(AzureJob.Title), culture));
                    options.Select.Add(AzureJobCultureExtensions.GetCultureSearchField(nameof(AzureJob.Description), culture));
                }
            }

            options.Filter = BuildSearchFilters(criteria);
            options.ScoringProfile = SearchConstants.DefaultScoringProfileName;

            if (!criteria.HasSearchTerm)
            {
                ApplyOrdering(options, criteria);
            }

            if (includeFacets)
            {
                foreach (var field in FacetFieldMapping.GetFacetableFields())
                {
                    options.Facets.Add($"{field},count:100");
                }

                options.Facets.Add($"{nameof(AzureJobResult.Division)},count:100");
            }

            return options;
        }

        /// <summary>
        /// Builds the OData search filters used by Azure Search from the given criteria.
        /// </summary>
        /// <remarks>
        /// Note it is case-sensitive.
        /// See https://docs.microsoft.com/en-us/azure/search/search-query-odata-filter
        /// </remarks>
        public string BuildSearchFilters(JobSearchCriteria criteria)
        {
            filterBuilder.Reset();

            filterBuilder
                .AppendNestedList(nameof(AzureJobResult.Teams), nameof(AzureJobTeam.Name), criteria.Team)
            .And()
                .AppendNestedList(nameof(AzureJobResult.Teams), nameof(AzureJobTeam.SubTeam), criteria.SubTeam)
            .And()
                .AppendList(nameof(AzureJobResult.ContractType), criteria.ContractType)
            .And()
               .AppendList(nameof(AzureJobResult.EmploymentType), criteria.EmploymentType)
            .And()
                .AppendList(nameof(AzureJobResult.WorkPattern), criteria.WorkPattern)
            .And()
                .AppendList(nameof(AzureJobResult.Company), criteria.Company)
            .And()
                .AppendList(nameof(AzureJobResult.ExperienceLevel), criteria.ExperienceLevel)
            .And()
                .AppendList(nameof(AzureJobResult.Division), criteria.Division)
            .And()
                .AppendBoolean(nameof(AzureJobResult.Remote), criteria.Remote);

            if (criteria.Location.Any())
            {
                filterBuilder.And().AppendNestedList(nameof(AzureJobResult.Locations), nameof(AzureJobLocation.City), criteria.Location);
            }
            else if (criteria.Region.Any())
            {
                filterBuilder.And().AppendNestedList(nameof(AzureJobResult.Locations), nameof(AzureJobLocation.Region), criteria.Region);
            }

            if (criteria.Country.Any())
            {
                filterBuilder.And().AppendNestedList(nameof(AzureJobResult.Locations), nameof(AzureJobLocation.Country), criteria.Country);
            }

            if (criteria.HasLatitudeLongitude)
            {
                filterBuilder.And().AppendLatLngNestedList(nameof(AzureJobResult.Locations), nameof(AzureJobLocation.LocationPoint), criteria.LatitudeLongitude, (double)criteria.Radius, distanceUnit: BasePackage.Models.DistanceUnit.Miles);
            }

            if (criteria.CreatedWithin.HasValue)
            {
                var endDate = DateTimeOffset.UtcNow - criteria.CreatedWithin.Value;
                filterBuilder.And().AppendDateRange(nameof(AzureJobResult.DisplayDate), endDate);
            }

            return filterBuilder.ToFilterString();
        }

        private static bool FieldExistsOnIndexModel(string field)
        {
            return typeof(AzureJob).GetProperty(field) != null ||
                typeof(AzureJobResult).GetProperty(field) != null;
        }

        private void ApplyOrdering(SearchOptions options, JobSearchCriteria criteria)
        {
            if (criteria.OrderBy == JobSearchCriteriaOrderBy.TitleAscending)
            {
                options.OrderBy.Add($"{nameof(AzureJob.Title)} asc");
            }
            else if (criteria.OrderBy == JobSearchCriteriaOrderBy.Distance && criteria.HasLatitudeLongitude && searchConfig.Value.UseDistanceScoring)
            {
                AddDistanceOrdering(options, criteria);
            }
            else if (criteria.HasLatitudeLongitude && searchConfig.Value.UseDistanceScoring)
            {
                // Legacy fallback: distance sorting when lat/lng is present but no explicit OrderBy
                AddDistanceOrdering(options, criteria);
            }
            else if (criteria.OrderBy == JobSearchCriteriaOrderBy.DisplayDate)
            {
                // Default: order by display date descending (Newest)
                options.OrderBy.Add($"{nameof(AzureJob.DisplayDate)} desc");
            }
        }

        private static void AddDistanceOrdering(SearchOptions options, JobSearchCriteria criteria)
        {
            var latitudeLongitude = criteria.LatitudeLongitude;

            if (latitudeLongitude == null)
            {
                return;
            }

            options.OrderBy.Add(string.Format(CultureInfo.InvariantCulture, "geo.distance({0}, geography'POINT({1} {2})')", nameof(AzureJob.PrimaryLocationPoint), latitudeLongitude.Longitude, latitudeLongitude.Latitude));
            options.ScoringParameters.Add(string.Format(CultureInfo.InvariantCulture, "{0}-{1},{2}", SearchConstants.CurrentLocationParameter, latitudeLongitude.Longitude, latitudeLongitude.Latitude));
            options.ScoringProfile = SearchConstants.DistanceScoringProfileName;
        }
    }
}
