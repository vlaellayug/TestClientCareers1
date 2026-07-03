using System.Reflection;
using Ph.Azure.Search.Services;

namespace Ph.AzureSearch.Tests.Models
{
    /// <summary>
    /// Edge-case companions to <see cref="SearchStateTests"/>. Pin behaviours that the
    /// main suite implies but does not assert directly: probe cooldown reset, coverage
    /// nulling, leaky-bucket coverage retention while healing, and exact delay boundaries.
    /// </summary>
    [TestClass]
    public class SearchStateServiceEdgeCaseTests
    {
        private SearchStateService _sut = null!;
        private TestLogger<SearchStateService> _logger = null!;

        [TestInitialize]
        public void Setup()
        {
            _logger = new TestLogger<SearchStateService>();
            _sut = new SearchStateService(_logger);
        }

        [TestMethod]
        public void TryBeginProbe_AfterCooldownExpires_ReturnsTrueAgain()
        {
            _sut.OpenCircuit();

            Assert.IsTrue(_sut.TryBeginProbe(), "First probe should be allowed.");
            Assert.IsFalse(_sut.TryBeginProbe(), "Within cooldown, second probe must be blocked.");

            // Backdate the last-probe timestamp by > 10s to simulate cooldown expiry.
            var staleProbe = DateTime.UtcNow - TimeSpan.FromSeconds(11);
            ForceSetPrivateLong("_lastProbeAtTicks", staleProbe.Ticks);

            Assert.IsTrue(_sut.TryBeginProbe(), "After cooldown expiry, probe should be allowed again.");
        }

        [TestMethod]
        public void UpdateCoverage_With_Null_Clears_Reduction()
        {
            _sut.UpdateCoverage(60);
            Assert.AreEqual(60d, _sut.MinCoverage);

            _sut.UpdateCoverage(null);

            Assert.IsNull(_sut.MinCoverage);
        }

        [TestMethod]
        public void UpdateCoverage_OutOfRange_IsClampedToPercent()
        {
            _sut.UpdateCoverage(150);
            Assert.AreEqual(100d, _sut.MinCoverage);

            _sut.UpdateCoverage(-20);
            Assert.AreEqual(0d, _sut.MinCoverage);
        }

        [TestMethod]
        public void RegisterSuccess_WhenCircuitClosed_DoesNotResetCoverage()
        {
            // Two failures + a manually-set coverage. Circuit not yet open.
            _sut.RegisterFailureAndMaybeOpenCircuit();
            _sut.RegisterFailureAndMaybeOpenCircuit();
            _sut.UpdateCoverage(50);
            Assert.IsFalse(_sut.IsCircuitOpen);

            _sut.RegisterSuccess();

            Assert.AreEqual(1, _sut.FailedRequests, "Closed-circuit success should leaky-bucket decrement, not reset.");
            Assert.AreEqual(50d, _sut.MinCoverage, "Coverage should remain reduced while failures persist.");
        }

        [TestMethod]
        public void GetFailedRequestDelay_At15Failures_CapsAt3Seconds()
        {
            for (int i = 0; i < 15; i++) _sut.FailedRequestsIncrease();

            Assert.AreEqual(TimeSpan.FromSeconds(3), _sut.GetFailedRequestDelay());
        }

        [TestMethod]
        public void GetFailedRequestDelay_At14Failures_StillLinear()
        {
            for (int i = 0; i < 14; i++) _sut.FailedRequestsIncrease();

            Assert.AreEqual(TimeSpan.FromMilliseconds(1400), _sut.GetFailedRequestDelay());
        }

        private void ForceSetPrivateLong(string fieldName, long value)
        {
            var field = typeof(SearchStateService).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Could not find private field '{fieldName}' via reflection.");
            field!.SetValue(_sut, value);
        }
    }
}
