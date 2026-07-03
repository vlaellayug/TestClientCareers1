using Ph.JobsBoard.Api.Configuration;
using Ph.JobsBoard.Facets;
using Ph.JobsBoard.Search;

namespace Ph.JobsBoard.Tests
{
    [TestClass]
    public class FilterFieldConfigurationTests
    {
        [TestMethod]
        public void BuildFilters_UsesLocalizedLabel_AndKeepsCanonicalValue()
        {
            var lookups = new JobSearchLookUps
            {
                ContractTypes = ["Full Time"],
                ContractTypeLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Full Time"] = "Tiempo Completo"
                }
            };

            var filters = FilterFieldConfiguration.BuildFilters(lookups);

            var contractType = filters.Single(filter => filter.Alias == JobSearchCriteria.QsContractType);
            var value = contractType.Values.Single();

            Assert.AreEqual("Tiempo Completo", value.Label);
            Assert.AreEqual("Full Time", value.Value);
        }

        [TestMethod]
        public void BuildFilters_WithFacets_UsesCanonicalValueForCountLookup()
        {
            var lookups = new JobSearchLookUps
            {
                ContractTypes = ["Full Time"],
                ContractTypeLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Full Time"] = "Tiempo Completo"
                }
            };

            var facets = new JobSearchFacets
            {
                ContractTypes = [new FacetValueCount { Value = "Full Time", Count = 12 }]
            };

            var filters = FilterFieldConfiguration.BuildFilters(lookups, facets);

            var contractType = filters.Single(filter => filter.Alias == JobSearchCriteria.QsContractType);
            var value = contractType.Values.Single();

            Assert.AreEqual("Tiempo Completo", value.Label);
            Assert.AreEqual("Full Time", value.Value);
            Assert.AreEqual(12, value.Count);
        }
    }
}
