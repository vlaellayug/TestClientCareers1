using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;

namespace Ph.Ats.SuccessFactors.Tests
{
    [TestClass]
    public class PickListServiceGetBestLabelTests
    {
        private static PicklistOption OptionWith(params (string Locale, string Label)[] labels) =>
            new()
            {
                Id = "1",
                ExternalCode = "code_1",
                PicklistLabels = new SapListWrapper<PicklistLabel>
                {
                    Results = labels
                        .Select(l => new PicklistLabel { Locale = l.Locale, Label = l.Label })
                        .ToList()
                }
            };

        [TestMethod]
        public void GetBestLabel_ExactLocale_IsPreferred()
        {
            var option = OptionWith(("en_US", "US label"), ("en_GB", "GB label"));

            Assert.AreEqual("GB label", PickListService.GetBestLabel(option, "en_GB", "en_GB"));
        }

        [TestMethod]
        public void GetBestLabel_UnsupportedLocale_FallsBackToConfiguredDefault_NotSapEnUs()
        {
            // An unsupported locale such as "es" matches nothing by exact or language-only rules.
            // It must resolve to the configured default (en_GB), not the SAP standard en_US.
            var option = OptionWith(("en_US", "US label"), ("en_GB", "GB label"));

            Assert.AreEqual("GB label", PickListService.GetBestLabel(option, "es", "en_GB"));
        }

        [TestMethod]
        public void GetBestLabel_UnsupportedLocale_HyphenatedConfiguredDefault_IsNormalised()
        {
            var option = OptionWith(("en_US", "US label"), ("en_GB", "GB label"));

            Assert.AreEqual("GB label", PickListService.GetBestLabel(option, "es", "en-GB"));
        }

        [TestMethod]
        public void GetBestLabel_LanguageOnly_PrefersConfiguredDefaultVariant_NotListOrder()
        {
            // Request "en" with default en_GB. en_US is listed first, but the en_GB variant must win.
            var option = OptionWith(("en_US", "US label"), ("en_GB", "GB label"));

            Assert.AreEqual("GB label", PickListService.GetBestLabel(option, "en", "en_GB"));
        }

        [TestMethod]
        public void GetBestLabel_LanguageOnly_DefaultVariantMissing_FallsBackToAnySameLanguage()
        {
            // Request "en" with default en_GB, but only en_US exists for that language.
            var option = OptionWith(("en_US", "US label"), ("fr_FR", "FR label"));

            Assert.AreEqual("US label", PickListService.GetBestLabel(option, "en", "en_GB"));
        }

        [TestMethod]
        public void GetBestLabel_LanguageOnlyMatch_IsUsedBeforeDefault()
        {
            // "fr" has no exact match but a language-only label exists; that wins over the default.
            var option = OptionWith(("fr_FR", "FR label"), ("en_GB", "GB label"));

            Assert.AreEqual("FR label", PickListService.GetBestLabel(option, "fr", "en_GB"));
        }

        [TestMethod]
        public void GetBestLabel_ConfiguredDefaultMissing_FallsBackToSapEnUs()
        {
            // No exact, no language-only, no configured-default label — last resort is SAP's en_US.
            var option = OptionWith(("en_US", "US label"), ("de_DE", "DE label"));

            Assert.AreEqual("US label", PickListService.GetBestLabel(option, "es", "en_GB"));
        }

        [TestMethod]
        public void GetBestLabel_NoLabels_FallsBackToExternalCode()
        {
            var option = new PicklistOption
            {
                Id = "1",
                ExternalCode = "code_1",
                PicklistLabels = new SapListWrapper<PicklistLabel> { Results = new List<PicklistLabel>() }
            };

            Assert.AreEqual("code_1", PickListService.GetBestLabel(option, "es", "en_GB"));
        }
    }
}
