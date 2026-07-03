namespace Ph.AzureSearch.Tests.FilterBuilder
{
    [TestClass]
    public class SearchFilterBuilderValidationTests : SearchFilterBuilderTestBase
    {
        [TestMethod]
        public void AppendFilter_InvalidOperator_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                this.FilterBuilder.AppendFilter("Team", "Marketing", "contains"));
        }

        [TestMethod]
        public void AppendList_InvalidLogicalOperator_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                this.FilterBuilder.AppendList("Team", TestTeams, "xor"));
        }

        [TestMethod]
        public void AppendArrayList_InvalidMatchOperator_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                this.FilterBuilder.AppendArrayList("Team", TestTeams, "some"));
        }

        [TestMethod]
        public void AppendFilter_InvalidField_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                this.FilterBuilder.AppendFilter("Team-Name", "Marketing"));
        }

        [TestMethod]
        public void AppendLatLng_NegativeRadius_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                this.FilterBuilder.AppendLatLng("Location", NewYork(), -1d));
        }

        [TestMethod]
        public void AppendSearchIn_ValueContainingDelimiter_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                this.FilterBuilder.AppendSearchIn("Team", ["Sales,EMEA", "Marketing"]));
        }
    }
}
