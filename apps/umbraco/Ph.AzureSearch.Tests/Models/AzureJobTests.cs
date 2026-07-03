using Ph.Azure.Search.Models;
using Ph.Jobs.Contracts;

namespace Ph.AzureSearch.Tests.Models
{
    [TestClass()]
    public class AzureJobTests
    {
        private AzureJobBase MockAzureJobBase = null!;

        [TestInitialize]
        public virtual void SetUp()
        {
            MockAzureJobBase = new AzureJobBase()
            {
                Id = "r-12345688",
                Title = "Umbraco Developer",
                Urls = [
                    new AzureJobUrl() { Culture = "en-US", IsDefault = true, Url = "/en-us/umbraco-developer" },
                    new AzureJobUrl() { Culture = "es", IsDefault = false, Url = "/es/el-umbraco-developeremento" },
                    new AzureJobUrl() { Culture = "fr-CA", IsDefault = false, Url = "/fr-ca/le-umbraco-developera"},
                    new AzureJobUrl() { Culture = "en-GB", IsDefault = false, Url = "/en-gb/umbraco-developer"},
                    new AzureJobUrl() { Culture = "fr", IsDefault = false, Url = "/fr/le-umbraco-developera"}
                ]
            };
        }

        /// </summary>
        [TestMethod()]
        [DataRow(null, "/en-us/umbraco-developer")]
        [DataRow("en-US", "/en-us/umbraco-developer")]
        [DataRow("en-us", "/en-us/umbraco-developer")]
        [DataRow("en-GB", "/en-gb/umbraco-developer")]
        [DataRow("es", "/es/el-umbraco-developeremento")]
        [DataRow("fr", "/fr/le-umbraco-developera")]
        [DataRow("fr-ca", "/fr-ca/le-umbraco-developera")]
        [DataRow("xxxx", "/en-us/umbraco-developer")]
        [DataRow("GB", "/en-gb/umbraco-developer")]
        public void GetJobUrl(string culture, string expectedUrl)
        {
            Assert.AreEqual(expectedUrl, MockAzureJobBase.Url(culture));
        }
    }
}
