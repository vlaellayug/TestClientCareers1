using Ph.JobsBoard.Api.Models;
using Ph.JobsBoard.Facets;
using Ph.JobsBoard.Search;

namespace Ph.JobsBoard.Api.Configuration
{
    /// <summary>
    /// Provides hardcoded configuration for filter fields
    /// TODO: Replace with Umbraco Dictionary for localization
    /// </summary>
    public static class FilterFieldConfiguration
    {
        /// <summary>
        /// Builds all filter fields with their values from lookup data
        /// Order matters - fields will be displayed in the order they appear here
        /// </summary>
        /// <param name="lookups">Lookup data for filter values</param>
        /// <param name="facets">Optional facet counts to include with filter values</param>
        public static List<FilterField> BuildFilters(JobSearchLookUps lookups, JobSearchFacets? facets = null)
        {
            return new List<FilterField>
            {
                // Keywords search textbox
                new FilterField
                {
                    Alias = JobSearchCriteria.QsSearchTerm,
                    Label = "Keywords",
                    FieldType = FilterFieldType.Textbox,
                    Placeholder = "Search by job title, skills, or keywords",
                    Validation = new FilterValidation { MaxLength = 200 },
                    Query = new FilterQuery { QueryKind = FilterQueryKind.Search }
                },

                // Geolocation group (Location + Lat/Lng + Radius)
                //new FilterField
                //{
                //    Alias = "geolocation",
                //    Label = "Location",
                //    FieldType = FilterFieldType.GeoLocation,
                //    ChildFields = new List<FilterField>
                //    {
                //        new FilterField
                //        {
                //            Alias = JobSearchCriteria.QsLocation,
                //            Label = "Location",
                //            FieldType = FilterFieldType.Textbox,
                //            Placeholder = "Type any location",
                //            IsHidden = false
                //        },
                //        new FilterField
                //        {
                //            Alias = JobSearchCriteria.QsLat,
                //            Label = "Latitude",
                //            FieldType = FilterFieldType.Textbox,
                //            IsHidden = true
                //        },
                //        new FilterField
                //        {
                //            Alias = JobSearchCriteria.QsLng,
                //            Label = "Longitude",
                //            FieldType = FilterFieldType.Textbox,
                //            IsHidden = true
                //        },
                //        new FilterField
                //        {
                //            Alias = JobSearchCriteria.QsRadius,
                //            Label = "Radius in Miles",
                //            FieldType = FilterFieldType.Range,
                //            DefaultValue = new List<string> { "150" },
                //            Validation = new FilterValidation { Min = 1, Max = 500 },
                //            Placeholder = "150"
                //        }
                //    }
                //},

                // Job Categories / Teams
                new FilterField
                {
                    Alias = JobSearchCriteria.QsTeam,
                    Label = "Job Category",
                    FieldType = FilterFieldType.DropdownMulti,
                    Placeholder = "Job Category",
                    Facetable = true,
                    Values = facets != null
                        ? MergeLookupsWithFacets(lookups.Teams, facets.Teams, lookups.TeamLabels)
                        : ToFilterValues(lookups.Teams, lookups.TeamLabels),
                    Query = new FilterQuery { FieldPath = "Teams/Name", QueryKind = FilterQueryKind.ComplexTypeCollection }
                },

                 // Sub Teams (depends on Teams)
                new FilterField
                {
                    Alias = JobSearchCriteria.QsSubTeam,
                    Label = "Sub Team",
                    FieldType = FilterFieldType.DropdownMulti,
                    Placeholder = "Sub Team",
                    DependsOn = [JobSearchCriteria.QsTeam],
                    MappingKey = ["teamToSubTeam"],
                    Facetable = true,
                    Values = facets != null
                        ? MergeLookupsWithFacets(lookups.SubTeams, facets.SubTeams, lookups.SubTeamLabels)
                        : ToFilterValues(lookups.SubTeams, lookups.SubTeamLabels),
                    Query = new FilterQuery { FieldPath = "Teams/SubTeam", QueryKind = FilterQueryKind.ComplexTypeCollection }
                },

                // Employment Type
                new FilterField
                {
                    Alias = JobSearchCriteria.QsEmploymentType,
                    Label = "Employment Type",
                    FieldType = FilterFieldType.DropdownMulti,
                    Placeholder = "Employment Type",
                    Facetable = true,
                    Values = facets != null
                        ? MergeLookupsWithFacets(lookups.EmploymentTypes, facets.EmploymentTypes, lookups.EmploymentTypeLabels)
                        : ToFilterValues(lookups.EmploymentTypes, lookups.EmploymentTypeLabels),
                    Query = new FilterQuery { FieldPath = "EmploymentType", QueryKind = FilterQueryKind.Simple }
                },

                // Work Pattern / Working Style
                new FilterField
                {
                    Alias = JobSearchCriteria.QsWorkPattern,
                    Label = "Working Style",
                    FieldType = FilterFieldType.DropdownMulti,
                    Placeholder = "Working Style",
                    Facetable = true,
                    Values = facets != null
                        ? MergeLookupsWithFacets(lookups.WorkPatterns, facets.WorkPatterns, lookups.WorkPatternLabels)
                        : ToFilterValues(lookups.WorkPatterns, lookups.WorkPatternLabels),
                    Query = new FilterQuery { FieldPath = "WorkPattern", QueryKind = FilterQueryKind.Simple }
                },

                // Companies/Brands
                new FilterField
                {
                    Alias = JobSearchCriteria.QsCompany,
                    Label = "Brands",
                    FieldType = FilterFieldType.DropdownMulti,
                    Placeholder = "Brands",
                    Facetable = true,
                    Values = facets != null
                        ? MergeLookupsWithFacets(lookups.Companies, facets.Companies, lookups.CompanyLabels)
                        : ToFilterValues(lookups.Companies, lookups.CompanyLabels),
                    Query = new FilterQuery { FieldPath = "Company", QueryKind = FilterQueryKind.Simple }
                },

                // Countries
                new FilterField
                {
                    Alias = JobSearchCriteria.QsCountry,
                    Label = "Country",
                    FieldType = FilterFieldType.DropdownMulti,
                    Placeholder = "Select countries",
                    Facetable = true,
                    Values = facets != null
                        ? MergeLookupsWithFacets(lookups.Countries, facets.Countries, lookups.CountryLabels)
                        : ToFilterValues(lookups.Countries, lookups.CountryLabels),
                    Query = new FilterQuery { FieldPath = "Locations/Country", QueryKind = FilterQueryKind.ComplexTypeCollection }
                },

                // Regions (depends on Country)
                new FilterField
                {
                    Alias = JobSearchCriteria.QsRegion,
                    Label = "Region",
                    FieldType = FilterFieldType.DropdownMulti,
                    DependsOn = [JobSearchCriteria.QsCountry],
                    MappingKey = ["countryToRegion"],
                    Placeholder = "Select regions",
                    Facetable = true,
                    Values = facets != null
                        ? MergeLookupsWithFacets(lookups.Regions, facets.Regions, lookups.RegionLabels)
                        : ToFilterValues(lookups.Regions, lookups.RegionLabels),
                    Query = new FilterQuery { FieldPath = "Locations/Region", QueryKind = FilterQueryKind.ComplexTypeCollection }
                },

                // Locations/Cities (depends on Region)
                new FilterField
                {
                    Alias = JobSearchCriteria.QsLocation,
                    Label = "City",
                    FieldType = FilterFieldType.DropdownMulti,
                    DependsOn = [JobSearchCriteria.QsRegion, JobSearchCriteria.QsCountry],
                    MappingKey = ["regionToCity", "countryToCity"],
                    Placeholder = "Select cities",
                    Facetable = true,
                    Values = facets != null
                        ? MergeLookupsWithFacets(lookups.Locations, facets.Locations, lookups.LocationLabels)
                        : ToFilterValues(lookups.Locations, lookups.LocationLabels),
                    Query = new FilterQuery { FieldPath = "Locations/City", QueryKind = FilterQueryKind.ComplexTypeCollection }
                },

                // Contract Types
                new FilterField
                {
                    Alias = JobSearchCriteria.QsContractType,
                    Label = "Contract Type",
                    FieldType = FilterFieldType.DropdownMulti,
                    Placeholder = "Select contract types",
                    Facetable = true,
                    Values = facets != null
                        ? MergeLookupsWithFacets(lookups.ContractTypes, facets.ContractTypes, lookups.ContractTypeLabels)
                        : ToFilterValues(lookups.ContractTypes, lookups.ContractTypeLabels),
                    Query = new FilterQuery { FieldPath = "ContractType", QueryKind = FilterQueryKind.Simple }
                },

                // Experience Levels
                new FilterField
                {
                    Alias = JobSearchCriteria.QsExperienceLevel,
                    Label = "Experience Level",
                    FieldType = FilterFieldType.DropdownMulti,
                    Placeholder = "Select experience levels",
                    Facetable = true,
                    Values = facets != null
                        ? MergeLookupsWithFacets(lookups.ExperienceLevels, facets.ExperienceLevels, lookups.ExperienceLevelLabels)
                        : ToFilterValues(lookups.ExperienceLevels, lookups.ExperienceLevelLabels),
                    Query = new FilterQuery { FieldPath = "ExperienceLevel", QueryKind = FilterQueryKind.Simple }
                },

                // Divisions
                new FilterField
                {
                    Alias = JobSearchCriteria.QsDivision,
                    Label = "Division",
                    FieldType = FilterFieldType.DropdownMulti,
                    Placeholder = "Select divisions",
                    Facetable = true,
                    Values = facets != null
                        ? MergeLookupsWithFacets(lookups.Divisions, facets.Divisions, lookups.DivisionLabels)
                        : ToFilterValues(lookups.Divisions, lookups.DivisionLabels),
                    Query = new FilterQuery { FieldPath = "Division", QueryKind = FilterQueryKind.Simple }
                },

                // Remote checkbox
                new FilterField
                {
                    Alias = JobSearchCriteria.QsRemote,
                    Label = "Remote positions only",
                    FieldType = FilterFieldType.Checkbox,
                    Query = new FilterQuery { FieldPath = "Remote", QueryKind = FilterQueryKind.Boolean }
                }
            };
        }

        /// <summary>
        /// Merges lookup values with facet counts (hybrid approach)
        /// Shows all values from lookups, with counts from facets where available
        /// </summary>
        private static List<FilterValue> MergeLookupsWithFacets(
            IEnumerable<string> lookupValues,
            List<FacetValueCount> facetCounts,
            IReadOnlyDictionary<string, string> labels)
        {
            var facetDict = facetCounts.ToDictionary(f => f.Value, f => f.Count);

            return lookupValues.Select(value => new FilterValue
            {
                Label = ResolveLabel(value, labels),
                Value = value,
                Count = facetDict.TryGetValue(value, out var count) ? count : 0
            }).ToList();
        }

        private static List<FilterValue> ToFilterValues(IEnumerable<string> lookupValues, IReadOnlyDictionary<string, string> labels)
        {
            return lookupValues.Select(value => new FilterValue
            {
                Label = ResolveLabel(value, labels),
                Value = value
            }).ToList();
        }

        private static string ResolveLabel(string value, IReadOnlyDictionary<string, string> labels)
        {
            return labels.TryGetValue(value, out var label) && !string.IsNullOrWhiteSpace(label)
                ? label
                : value;
        }
    }
}
