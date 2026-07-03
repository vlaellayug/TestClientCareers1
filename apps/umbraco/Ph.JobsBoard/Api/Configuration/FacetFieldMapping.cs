using Ph.Jobs.Contracts;
using Ph.JobsBoard.Search;

namespace Ph.JobsBoard.Api.Configuration
{
    /// <summary>
    /// Maps filter field aliases to Azure Search facetable field names
    /// </summary>
    public static class FacetFieldMapping
    {
        /// <summary>
        /// Gets the mapping between filter aliases and Azure Search facet field names
        /// </summary>
        public static Dictionary<string, string> GetFacetMappings()
        {
            return new Dictionary<string, string>
            {
                { JobSearchCriteria.QsTeam, $"{nameof(AzureJobResult.Teams)}/{nameof(AzureJobTeam.Name)}" },
                { JobSearchCriteria.QsSubTeam, $"{nameof(AzureJobResult.Teams)}/{nameof(AzureJobTeam.SubTeam)}" },
                { JobSearchCriteria.QsEmploymentType, nameof(AzureJobResult.EmploymentType) },
                { JobSearchCriteria.QsWorkPattern, nameof(AzureJobResult.WorkPattern) },
                { JobSearchCriteria.QsCompany, nameof(AzureJobResult.Company) },
                { JobSearchCriteria.QsCountry, $"{nameof(AzureJobResult.Locations)}/{nameof(AzureJobLocation.Country)}" },
                { JobSearchCriteria.QsRegion, $"{nameof(AzureJobResult.Locations)}/{nameof(AzureJobLocation.Region)}" },
                { JobSearchCriteria.QsLocation, $"{nameof(AzureJobResult.Locations)}/{nameof(AzureJobLocation.City)}" },
                { JobSearchCriteria.QsContractType, nameof(AzureJobResult.ContractType) },
                { JobSearchCriteria.QsExperienceLevel, nameof(AzureJobResult.ExperienceLevel) }
            };
        }

        /// <summary>
        /// Gets the list of facetable field names for Azure Search queries
        /// </summary>
        public static IEnumerable<string> GetFacetableFields()
        {
            return GetFacetMappings().Values.Distinct();
        }
    }
}
