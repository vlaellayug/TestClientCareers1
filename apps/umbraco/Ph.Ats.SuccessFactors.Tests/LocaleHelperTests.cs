using Ph.Ats.SuccessFactors.Helpers;
using Ph.Ats.SuccessFactors.Models;

namespace Ph.Ats.SuccessFactors.Tests
{
    [TestClass]
    public class LocaleHelperTests
    {
        [TestMethod]
        public void NormaliseLocale_SuppliedLocale_IsUnderscoredAndUsed()
        {
            Assert.AreEqual("en_GB", LocaleHelper.NormaliseLocale("en-GB", "en_US"));
        }

        [TestMethod]
        public void NormaliseLocale_NullLocale_NoDefaultSupplied_FallsBackToSapEnUs()
        {
            // Preserves SuccessFactors' standard en_US last-resort for callers that don't thread a config default.
            Assert.AreEqual(DefaultValues.Locale, LocaleHelper.NormaliseLocale(null));
            Assert.AreEqual("en_US", LocaleHelper.NormaliseLocale(null));
        }

        [TestMethod]
        public void NormaliseLocale_NullLocale_UsesConfiguredDefault()
        {
            Assert.AreEqual("en_GB", LocaleHelper.NormaliseLocale(null, "en_GB"));
        }

        [TestMethod]
        public void NormaliseLocale_EmptyLocale_UsesConfiguredDefault()
        {
            Assert.AreEqual("en_GB", LocaleHelper.NormaliseLocale(string.Empty, "en_GB"));
        }

        [TestMethod]
        public void NormaliseLocale_HyphenatedDefault_IsUnderscored()
        {
            Assert.AreEqual("en_GB", LocaleHelper.NormaliseLocale(null, "en-GB"));
        }

        [TestMethod]
        public void NormaliseLocale_EmptyDefault_FallsBackToSapEnUs()
        {
            Assert.AreEqual("en_US", LocaleHelper.NormaliseLocale(null, string.Empty));
        }
    }
}
