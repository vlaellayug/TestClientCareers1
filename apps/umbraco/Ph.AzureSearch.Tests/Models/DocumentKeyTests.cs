using Ph.BasePackage.Helpers;

namespace Ph.AzureSearch.Tests.Models
{
    /// <summary>
    /// Ensures the key (identifier) used for Azure Document is valid
    /// (Keys can only contain letters, digits, underscore (_), dash (-), or equal sign (=))
    /// </summary>
    [TestClass()]
    public class DocumentKeyTests
    {
        [TestMethod()]
        [DataRow("Abcdef-1")]
        [DataRow("RE-1_Xyz")]
        [DataRow("rs_50000X")]
        public void IsValidDocumentKey(string key)
        {
            Assert.IsTrue(AzureDocumentHelper.IsValidAzureKey(key));
        }

        [TestMethod()]
        [DataRow("<script>12121212")]
        [DataRow("&amp;dsadsadsadsd")]
        [DataRow("{[]json")]
        [DataRow("{ddsdsds}")]
        [DataRow("index.php")]
        public void IsInvalidDocumentKey(string key)
        {
            Assert.IsFalse(AzureDocumentHelper.IsValidAzureKey(key));
        }
    }
}
