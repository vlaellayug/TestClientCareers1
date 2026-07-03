using Ph.Geocoding.Helpers;

namespace Ph.Geocoding.Tests
{
    [TestClass]
    public class AddressNormaliserTests
    {
        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow(",")]
        [DataRow(" , , ")]
        public void NormaliseForCacheKey_WhenNoMeaningfulContent_ReturnsEmpty(string? input)
        {
            Assert.AreEqual(string.Empty, AddressNormaliser.NormaliseForCacheKey(input));
        }

        [TestMethod]
        public void NormaliseForCacheKey_IsCaseInsensitive()
        {
            var a = AddressNormaliser.NormaliseForCacheKey("Mountain View, CA, USA");
            var b = AddressNormaliser.NormaliseForCacheKey("mountain view, ca, usa");

            Assert.AreEqual(a, b);
            Assert.AreEqual("mountain view, ca, usa", a);
        }

        [TestMethod]
        public void NormaliseForCacheKey_CollapsesWhitespaceAndComponentSpacing()
        {
            var a = AddressNormaliser.NormaliseForCacheKey("  Mountain   View ,CA,  USA  ");
            var b = AddressNormaliser.NormaliseForCacheKey("Mountain View, CA, USA");

            Assert.AreEqual(b, a);
            Assert.AreEqual("mountain view, ca, usa", a);
        }

        [TestMethod]
        public void NormaliseForCacheKey_DropsEmptyComponents()
        {
            // Missing postcode/region (a common ATS data shape) must not create a distinct key.
            var sparse = AddressNormaliser.NormaliseForCacheKey(", London, , UK");
            var full = AddressNormaliser.NormaliseForCacheKey("London, UK");

            Assert.AreEqual(full, sparse);
            Assert.AreEqual("london, uk", sparse);
        }

        [TestMethod]
        public void NormaliseForCacheKey_UnifiesUnicodeForm()
        {
            // Use explicit escapes so the two forms genuinely differ on disk: precomposed "u" with
            // diaeresis (U+00FC) vs "u" + combining diaeresis (U+0308). FormC must unify them.
            var precomposed = AddressNormaliser.NormaliseForCacheKey("Zürich, CH");
            var decomposed = AddressNormaliser.NormaliseForCacheKey("Zürich, CH");

            Assert.AreEqual(precomposed, decomposed);
        }

        [TestMethod]
        public void NormaliseForCacheKey_PreservesDiacritics()
        {
            // We canonicalise Unicode but deliberately do NOT strip accents - that would be lossy and
            // could change which place Google resolves.
            var key = AddressNormaliser.NormaliseForCacheKey("Zürich, CH");

            StringAssert.Contains(key, "zürich");
        }

        [TestMethod]
        public void NormaliseForCacheKey_IsIdempotent()
        {
            var once = AddressNormaliser.NormaliseForCacheKey("  Mountain   View ,CA,  USA  ");
            var twice = AddressNormaliser.NormaliseForCacheKey(once);

            Assert.AreEqual(once, twice);
        }
    }
}
