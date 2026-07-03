using Ph.BasePackage.Models;

namespace Ph.AzureSearch.Tests.FilterBuilder
{
    /// <summary>
    /// Search filter builder tests focused on geographic distance filters and complex query composition.
    /// </summary>
    [TestClass]
    public class SearchFilterBuilderGeoTests : SearchFilterBuilderTestBase
    {
        [TestMethod]
        public void AppendLatLng_BuildsExpectedFilter()
        {
            this.FilterBuilder.AppendLatLng("Location", NewYork(), 10d);
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("geo.distance(Location, geography'POINT(-74.006 40.7128)') le 10", result);
        }

        [TestMethod]
        public void AppendLatLngNestedList_Miles_ConvertsToKilometers()
        {
            this.FilterBuilder.AppendLatLngNestedList("Stores", "Location", LosAngeles(), 5.0, DistanceUnit.Miles);
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "Stores/any(loc: geo.distance(loc/Location, geography'POINT(-118.2437 34.0522)') le 8.0467)",
                result);
        }

        [TestMethod]
        public void AppendComplexAndQuery_BuildsExpectedFilter()
        {
            this.FilterBuilder
                .AppendList("Team", TestTeams)
                .And()
                .AppendLatLng("Location", NorthWales(), 100d)
                .And()
                .AppendArrayList("Location", TestLocations);

            DateTimeOffset endDate = new(2024, 5, 25, 14, 30, 0, TimeSpan.Zero);
            this.FilterBuilder.And().AppendDateRange("DisplayDate", endDate);

            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "(Team eq 'Marketing' or Team eq 'Information Technology' or Team eq 'Cheese Masters') and geo.distance(Location, geography'POINT(-3.12323 53.14343)') le 100 and (Location/any(x: x eq 'Liverpool' or x eq 'London' or x eq 'New York')) and (DisplayDate gt 2024-05-25T14:30:00.0000000+00:00)",
                result);
        }

        [TestMethod]
        public void AppendComplexDefaultNoChain_BuildsExpectedFilter()
        {
            this.FilterBuilder.AppendList("Team", TestTeams);
            this.FilterBuilder.AppendLatLng("Location", NorthWales(), 100d);
            this.FilterBuilder.AppendArrayList("Location", TestLocations);

            DateTimeOffset endDate = new(2024, 5, 25, 14, 30, 0, TimeSpan.Zero);
            this.FilterBuilder.AppendDateRange("DisplayDate", endDate);

            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "(Team eq 'Marketing' or Team eq 'Information Technology' or Team eq 'Cheese Masters') and geo.distance(Location, geography'POINT(-3.12323 53.14343)') le 100 and (Location/any(x: x eq 'Liverpool' or x eq 'London' or x eq 'New York')) and (DisplayDate gt 2024-05-25T14:30:00.0000000+00:00)",
                result);
        }

        [TestMethod]
        public void AppendComplexOrQuery_BuildsExpectedFilter()
        {
            this.FilterBuilder
                .AppendList("Team", TestTeams)
                .Or()
                .AppendLatLng("Location", NorthWales(), 100d)
                .Or()
                .AppendArrayList("Location", TestLocations);

            DateTimeOffset endDate = new(2024, 5, 25, 14, 30, 0, TimeSpan.Zero);
            this.FilterBuilder.Or().AppendDateRange("DisplayDate", endDate);

            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "(Team eq 'Marketing' or Team eq 'Information Technology' or Team eq 'Cheese Masters') or geo.distance(Location, geography'POINT(-3.12323 53.14343)') le 100 or (Location/any(x: x eq 'Liverpool' or x eq 'London' or x eq 'New York')) or (DisplayDate gt 2024-05-25T14:30:00.0000000+00:00)",
                result);
        }
    }
}
