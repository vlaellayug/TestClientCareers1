using Ph.Azure.Search.Services;
using Ph.BasePackage.Models;

namespace Ph.AzureSearch.Tests.FilterBuilder
{
    /// <summary>
    /// Shared base class for SearchFilterBuilder unit tests, providing common test data and setup.
    /// </summary>
    public abstract class SearchFilterBuilderTestBase
    {
        protected static readonly string[] TestTeams =
        [
            "Marketing",
            "Information Technology",
            "Cheese Masters"
        ];

        protected static readonly string[] TestLocations =
        [
            "Liverpool",
            "London",
            "New York"
        ];

        protected SearchFilterBuilder FilterBuilder { get; private set; } = null!;

        [TestInitialize]
        public void Setup()
        {
            this.FilterBuilder = new SearchFilterBuilder();
        }

        protected static LatLng NewYork() => new(40.7128, -74.0060);

        protected static LatLng LosAngeles() => new(34.0522, -118.2437);

        protected static LatLng NorthWales() => new(53.14343, -3.12323);
    }
}
