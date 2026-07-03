using Ph.Import.Core.Localization;
using Ph.JobsBoard.Search;

namespace Ph.JobsBoard.Tests
{
    [TestClass]
    public class LookupLabelResolverTests
    {
        private readonly LookupLabelResolver resolver = new();

        [TestMethod]
        public void Resolve_NullCulture_ReturnsDefaultLabel()
        {
            var option = new LocalizedLookupOption { Value = "fulltime", Label = "Full Time" };

            Assert.AreEqual("Full Time", resolver.Resolve(option, null));
        }

        [TestMethod]
        public void Resolve_ExactCultureMatch_ReturnsLocalisedLabel()
        {
            var option = new LocalizedLookupOption
            {
                Value = "fulltime",
                Label = "Full Time",
                Labels = { ["es-ES"] = "Tiempo Completo" }
            };

            Assert.AreEqual("Tiempo Completo", resolver.Resolve(option, "es-ES"));
        }

        [TestMethod]
        public void Resolve_BaseLanguageFallback_WhenExactMissing()
        {
            var option = new LocalizedLookupOption
            {
                Value = "fulltime",
                Label = "Full Time",
                Labels = { ["es"] = "Jornada Completa" }
            };

            Assert.AreEqual("Jornada Completa", resolver.Resolve(option, "es-MX"));
        }

        [TestMethod]
        public void Resolve_FallsBackToDefaultLabel_WhenCultureUnsupported()
        {
            var option = new LocalizedLookupOption
            {
                Value = "fulltime",
                Label = "Full Time",
                Labels = { ["es"] = "Jornada Completa" }
            };

            Assert.AreEqual("Full Time", resolver.Resolve(option, "de"));
        }

        [TestMethod]
        public void Resolve_UnderscoreSeparator_NormalisedToDash()
        {
            var option = new LocalizedLookupOption
            {
                Value = "fulltime",
                Label = "Full Time",
                Labels = { ["es-ES"] = "Tiempo Completo" }
            };

            Assert.AreEqual("Tiempo Completo", resolver.Resolve(option, "es_ES"));
        }
    }
}
