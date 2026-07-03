using Ph.Azure.Search;
using Ph.Azure.Search.Extensions;
using Ph.Azure.Search.Models;
using Ph.Jobs.Contracts;

namespace Ph.AzureSearch.Tests.Models
{
    [TestClass]
    public class AzureJobCultureExtensionsTests
    {
        private sealed class JobWithSuffixedField : AzureJobResult
        {
            public string? Title_De { get; set; }
        }

        [TestMethod]
        public void GetCulturePropertyValue_ReadsFromLocalizedFields_ExactCulture()
        {
            var job = new AzureJobResult
            {
                Title = "Senior Engineer",
                LocalizedFields =
                [
                    new AzureJobLocalizedField { Field = "Title", Culture = "es-ES", Value = "Ingeniero Senior" }
                ]
            };

            Assert.AreEqual("Ingeniero Senior", job.GetCulturePropertyValue(nameof(AzureJobResult.Title), "es-ES"));
        }

        [TestMethod]
        public void GetCulturePropertyValue_ReadsFromLocalizedFields_BaseLanguageFallback()
        {
            var job = new AzureJobResult
            {
                Title = "Senior Engineer",
                LocalizedFields =
                [
                    new AzureJobLocalizedField { Field = "Title", Culture = "es", Value = "Ingeniero Senior" }
                ]
            };

            Assert.AreEqual("Ingeniero Senior", job.GetCulturePropertyValue(nameof(AzureJobResult.Title), "es-MX"));
        }

        [TestMethod]
        public void GetCulturePropertyValue_FallsBackToSuffixedProperty()
        {
            var job = new JobWithSuffixedField
            {
                Title = "Senior Engineer",
                Title_De = "Senior-Ingenieur"
            };

            Assert.AreEqual("Senior-Ingenieur", job.GetCulturePropertyValue(nameof(AzureJobResult.Title), "de"));
        }

        [TestMethod]
        public void GetCulturePropertyValue_ReturnsBase_WhenNoLocalisedSourceMatches()
        {
            var job = new AzureJobResult { Title = "Senior Engineer" };

            Assert.AreEqual("Senior Engineer", job.GetCulturePropertyValue(nameof(AzureJobResult.Title), "fr"));
        }

        [TestMethod]
        public void GetCulturePropertyValue_NullCulture_ReturnsBase()
        {
            var job = new AzureJobResult
            {
                Title = "Base",
                LocalizedFields =
                [
                    new AzureJobLocalizedField { Field = "Title", Culture = "es", Value = "Localizado" }
                ]
            };

            Assert.AreEqual("Base", job.GetCulturePropertyValue(nameof(AzureJobResult.Title), null));
        }

        [TestMethod]
        public void IsCultureSupported_NoOptions_AcceptsAnyNonEmptyCulture()
        {
            Assert.IsTrue(AzureJobCultureExtensions.IsCultureSupported("fr-CA", null));
            Assert.IsFalse(AzureJobCultureExtensions.IsCultureSupported("", null));
            Assert.IsFalse(AzureJobCultureExtensions.IsCultureSupported(null, null));
        }

        [TestMethod]
        public void IsCultureSupported_WithSupportedCultures_MatchesExactAndBaseLanguage()
        {
            var options = new MultilingualSearchOptions { SupportedCultures = ["es", "fr-CA"] };

            Assert.IsTrue(AzureJobCultureExtensions.IsCultureSupported("es", options));
            Assert.IsTrue(AzureJobCultureExtensions.IsCultureSupported("es-MX", options), "base language match");
            Assert.IsTrue(AzureJobCultureExtensions.IsCultureSupported("fr-CA", options));
            Assert.IsTrue(AzureJobCultureExtensions.IsCultureSupported("fr", options), "base language extracted from supported region code");
            Assert.IsFalse(AzureJobCultureExtensions.IsCultureSupported("de", options));
        }

        [TestMethod]
        public void GetCultureSearchField_AppendsSuffix()
        {
            Assert.AreEqual("Title_De", AzureJobCultureExtensions.GetCultureSearchField("Title", "de"));
            Assert.AreEqual("Title_Es", AzureJobCultureExtensions.GetCultureSearchField("Title", "es-ES"));
            Assert.AreEqual("Title", AzureJobCultureExtensions.GetCultureSearchField("Title", null));
        }
    }
}
