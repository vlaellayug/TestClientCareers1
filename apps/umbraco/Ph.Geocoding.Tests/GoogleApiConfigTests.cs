using Ph.Geocoding;

namespace Ph.Geocoding.Tests
{
    [TestClass]
    public class GoogleApiConfigTests
    {
        [TestMethod]
        public void IsAvailable_WhenEnabledAndKeyPresent_IsTrue()
        {
            var config = new GoogleApiConfig { Enabled = true, GeocodingApiKey = "a-key" };

            Assert.IsTrue(config.IsAvailable);
            Assert.IsFalse(config.IsEnabledButUnconfigured);
        }

        [TestMethod]
        public void IsAvailable_WhenDisabled_IsFalseEvenWithKey()
        {
            var config = new GoogleApiConfig { Enabled = false, GeocodingApiKey = "a-key" };

            Assert.IsFalse(config.IsAvailable);
            Assert.IsFalse(config.IsEnabledButUnconfigured, "Disabled is not a misconfiguration");
        }

        [TestMethod]
        public void IsEnabledButUnconfigured_WhenEnabledWithoutKey_IsTrue()
        {
            var config = new GoogleApiConfig { Enabled = true, GeocodingApiKey = "   " };

            Assert.IsFalse(config.IsAvailable);
            Assert.IsTrue(config.IsEnabledButUnconfigured, "Enabled with no key is the warn-worthy state");
        }

        [TestMethod]
        public void Defaults_AreDisabledAndUnavailable()
        {
            var config = new GoogleApiConfig();

            Assert.IsFalse(config.Enabled);
            Assert.IsFalse(config.IsAvailable);
            Assert.IsFalse(config.IsEnabledButUnconfigured);
        }

        [TestMethod]
        public void ConsecutiveFailureThreshold_HasSensibleDefault()
        {
            Assert.AreEqual(5, new GoogleApiConfig().ConsecutiveFailureThreshold);
        }
    }
}
