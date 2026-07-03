using System.Reflection;
using Microsoft.Extensions.Logging;
using Ph.Azure.Search.Services;

namespace Ph.AzureSearch.Tests.Models
{
    /// <summary>
    /// SearchState tests
    /// </summary>
    [TestClass]
    public class SearchStateTests
    {
        private SearchStateService _sut = null!;
        private TestLogger<SearchStateService> _logger = null!;

        [TestInitialize]
        public void Setup()
        {
            _logger = new TestLogger<SearchStateService>();
            _sut = new SearchStateService(_logger);
        }

        #region Basic Counters

        [TestMethod]
        public void Constructor_InitializesToZeroState()
        {
            Assert.AreEqual(0, _sut.FailedRequests);
            Assert.IsNull(_sut.MinCoverage);
            Assert.IsFalse(_sut.IsReduced);
            Assert.IsFalse(_sut.IsThrottled);
            Assert.IsFalse(_sut.IsCircuitOpen);
        }

        [TestMethod]
        public void FailedRequestsIncrease_IncrementsCounter()
        {
            var result = _sut.FailedRequestsIncrease();

            Assert.AreEqual(1, result);
            Assert.AreEqual(1, _sut.FailedRequests);
            Assert.IsTrue(_sut.IsReduced);
        }

        [TestMethod]
        public void FailedRequestsIncrease_CapsAt100()
        {
            for (int i = 0; i < 150; i++)
            {
                _sut.FailedRequestsIncrease();
            }

            Assert.AreEqual(100, _sut.FailedRequests);
        }

        [TestMethod]
        public void FailedRequestsReduce_DecrementsCounter()
        {
            _sut.FailedRequestsIncrease(); // 1
            _sut.FailedRequestsIncrease(); // 2

            var result = _sut.FailedRequestsReduce();

            Assert.AreEqual(1, result);
            Assert.AreEqual(1, _sut.FailedRequests);
        }

        [TestMethod]
        public void FailedRequestsReduce_FloorsAtZero()
        {
            _sut.FailedRequestsIncrease(); // 1

            _sut.FailedRequestsReduce(); // 0
            var result = _sut.FailedRequestsReduce(); // still 0

            Assert.AreEqual(0, result);
            Assert.AreEqual(0, _sut.FailedRequests);
        }

        [TestMethod]
        public void FailedRequestsReset_ClearsAllState()
        {
            _sut.FailedRequestsIncrease();
            _sut.UpdateCoverage(50);

            _sut.FailedRequestsReset();

            Assert.AreEqual(0, _sut.FailedRequests);
            Assert.IsNull(_sut.MinCoverage);
            Assert.IsFalse(_sut.IsCircuitOpen);
            Assert.IsFalse(_sut.IsThrottled);
        }

        #endregion

        #region Coverage Logic

        [TestMethod]
        public void ReduceCoverage_FirstCall_SetsTo90()
        {
            var result = _sut.ReduceCoverage();

            Assert.IsNotNull(result);
            Assert.AreEqual(90d, result.Value);
            Assert.AreEqual(90d, _sut.MinCoverage!.Value);
        }

        [TestMethod]
        public void ReduceCoverage_SubsequentCalls_StepsDownBy10()
        {
            _sut.ReduceCoverage(); // 90
            var result = _sut.ReduceCoverage(); // 80

            Assert.AreEqual(80d, result!.Value);
        }

        [TestMethod]
        public void ReduceCoverage_FloorsAt25()
        {
            for (int i = 0; i < 50; i++)
            {
                _sut.ReduceCoverage();
            }

            Assert.AreEqual(25d, _sut.MinCoverage!.Value);
        }

        [TestMethod]
        public void UpdateCoverage_SetsSpecificValue()
        {
            _sut.UpdateCoverage(42.5);
            Assert.AreEqual(42.5, _sut.MinCoverage);
        }

        [TestMethod]
        public void UpdateCoverage_Null_ResetsValue()
        {
            _sut.UpdateCoverage(50);
            _sut.UpdateCoverage(null);
            Assert.IsNull(_sut.MinCoverage);
        }

        [TestMethod]
        public void FailedRequestsReduce_ToZero_ResetsCoverage()
        {
            _sut.FailedRequestsIncrease();
            _sut.UpdateCoverage(50);

            Assert.IsNotNull(_sut.MinCoverage);

            _sut.FailedRequestsReduce(); // -> 0

            Assert.AreEqual(0, _sut.FailedRequests);
            Assert.IsNull(_sut.MinCoverage);
        }

        #endregion

        #region Delay Logic

        [TestMethod]
        public void GetFailedRequestDelay_ZeroFailures_ReturnsZero()
        {
            Assert.AreEqual(TimeSpan.Zero, _sut.GetFailedRequestDelay());
        }

        [TestMethod]
        public void GetFailedRequestDelay_1to3Failures_Returns100ms()
        {
            _sut.FailedRequestsIncrease(); // 1
            Assert.AreEqual(TimeSpan.FromMilliseconds(100), _sut.GetFailedRequestDelay());

            _sut.FailedRequestsIncrease(); // 2
            Assert.AreEqual(TimeSpan.FromMilliseconds(100), _sut.GetFailedRequestDelay());

            _sut.FailedRequestsIncrease(); // 3
            Assert.AreEqual(TimeSpan.FromMilliseconds(100), _sut.GetFailedRequestDelay());
        }

        [TestMethod]
        public void GetFailedRequestDelay_LinearPhase_ReturnsFailedTimes100()
        {
            for (int i = 0; i < 10; i++) _sut.FailedRequestsIncrease();

            Assert.AreEqual(TimeSpan.FromSeconds(1), _sut.GetFailedRequestDelay());
        }

        [TestMethod]
        public void GetFailedRequestDelay_CapPhase_Returns3Seconds()
        {
            for (int i = 0; i < 20; i++) _sut.FailedRequestsIncrease();

            Assert.AreEqual(TimeSpan.FromSeconds(3), _sut.GetFailedRequestDelay());
        }

        #endregion

        #region Circuit Breaker (New)

        [TestMethod]
        public void RegisterFailureAndMaybeOpenCircuit_OpensAfter3Failures()
        {
            Assert.IsFalse(_sut.IsCircuitOpen);

            _sut.RegisterFailureAndMaybeOpenCircuit(); // 1
            Assert.IsFalse(_sut.IsCircuitOpen);

            _sut.RegisterFailureAndMaybeOpenCircuit(); // 2
            Assert.IsFalse(_sut.IsCircuitOpen);

            _sut.RegisterFailureAndMaybeOpenCircuit(); // 3 -> open
            Assert.IsTrue(_sut.IsCircuitOpen);
            Assert.IsTrue(_sut.IsThrottled);
        }

        [TestMethod]
        public void RegisterSuccess_FirstSuccess_ResetsFailuresAndClosesCircuit()
        {
            // Arrange: open circuit by driving failures to 3
            _sut.RegisterFailureAndMaybeOpenCircuit();
            _sut.RegisterFailureAndMaybeOpenCircuit();
            _sut.RegisterFailureAndMaybeOpenCircuit();

            Assert.IsTrue(_sut.IsCircuitOpen);
            Assert.IsGreaterThanOrEqualTo(3, _sut.FailedRequests);

            // Act: one success should reset everything
            _sut.RegisterSuccess();

            // Assert
            Assert.AreEqual(0, _sut.FailedRequests);
            Assert.IsFalse(_sut.IsCircuitOpen);
            Assert.IsFalse(_sut.IsThrottled);
            Assert.IsNull(_sut.MinCoverage);
        }

        [TestMethod]
        public void RegisterSuccess_WhenAlreadyHealthy_DoesNothing()
        {
            Assert.AreEqual(0, _sut.FailedRequests);
            Assert.IsFalse(_sut.IsCircuitOpen);

            _sut.RegisterSuccess();

            Assert.AreEqual(0, _sut.FailedRequests);
            Assert.IsFalse(_sut.IsCircuitOpen);
        }

        [TestMethod]
        public void TryBeginProbe_WhenCircuitOpenAndWithinCooldown_ReturnsFalse()
        {
            // 1. Trigger the circuit naturally or via reflection
            _sut.OpenCircuit();

            // 2. Immediate probe should return true because of the logic:
            // "if (!IsCircuitOpen) return true"
            // Wait... if the circuit JUST opened, IsCircuitOpen is TRUE.
            // So it checks the probe timer.

            _sut.TryBeginProbe(); // Sets the first probe timestamp to 'now'
            var canProbeAgain = _sut.TryBeginProbe(); // Second attempt immediately

            Assert.IsFalse(canProbeAgain, "Should block subsequent probes during the cooldown.");
        }

        [TestMethod]
        public void TryBeginProbe_WhenCircuitExpired_ReturnsTrueRegardlessOfProbeTimer()
        {
            // If the circuit has been open for 31 seconds, it is no longer 'Open'
            var openedAt = DateTime.UtcNow - TimeSpan.FromSeconds(31);
            ForceSetPrivateLong("_circuitOpenedAtTicks", openedAt.Ticks);

            // Act: Logic says "if (!IsCircuitOpen) return true"
            // Since 31s > 30s, IsCircuitOpen is FALSE.
            var result = _sut.TryBeginProbe();

            Assert.IsTrue(result, "Should allow requests once the circuit duration has expired.");
        }

        [TestMethod]
        public void OpenCircuit_And_CloseCircuit_LogOnlyOnTransitions()
        {
            _sut.OpenCircuit();
            _sut.OpenCircuit();

            // Check WarningCount, not ErrorCount
            Assert.AreEqual(1, _logger.WarningCount, "Should log circuit warning only once.");

            _sut.CloseCircuit();
            _sut.CloseCircuit();

            Assert.AreEqual(1, _logger.InformationCount, "Should log circuit closed only once.");
        }

        #endregion

        #region Concurrency (Interlocked)

        [TestMethod]
        public void ParallelIncrements_ShouldHitMaxExactly()
        {
            Parallel.For(0, 1000, _ => _sut.FailedRequestsIncrease());

            Assert.AreEqual(100, _sut.FailedRequests);
        }

        [TestMethod]
        public void ParallelReduceCoverage_ShouldNotCorruptState()
        {
            Parallel.For(0, 100, _ => _sut.ReduceCoverage());

            Assert.AreEqual(25d, _sut.MinCoverage!.Value);
        }

        [TestMethod]
        public void ParallelIncrementAndReduce_ShouldMaintainIntegrity()
        {
            for (int i = 0; i < 50; i++) _sut.FailedRequestsIncrease();

            Parallel.Invoke(
                () => Parallel.For(0, 1000, _ => _sut.FailedRequestsIncrease()),
                () => Parallel.For(0, 1000, _ => _sut.FailedRequestsReduce())
            );

            Assert.IsGreaterThanOrEqualTo(0, _sut.FailedRequests);
            Assert.IsLessThanOrEqualTo(100, _sut.FailedRequests);
        }

        /// <summary>
        /// 1. The "Smart Heal" Test (Leaky Bucket)
        /// This ensures that "Functional Successes" (like a 404) heal the state gradually but don't accidentally wipe out the memory of a struggling service.
        /// </summary>
        [TestMethod]
        public void RegisterSuccess_InClosedState_OnlyDecrementsCounter()
        {
            // Arrange: 2 failures (threshold is 3)
            _sut.RegisterFailureAndMaybeOpenCircuit();
            _sut.RegisterFailureAndMaybeOpenCircuit();
            Assert.AreEqual(2, _sut.FailedRequests);

            // Act: A "Success" (e.g., from a 404) occurs
            _sut.RegisterSuccess();

            // Assert: It should be 1, not 0
            Assert.AreEqual(1, _sut.FailedRequests, "Closed circuit should heal gradually, not reset to zero.");
            Assert.IsFalse(_sut.IsCircuitOpen);
        }

        /// <summary>
        /// Interleaved Failure/Success Test
        /// This tests a real-world "flapping" service.If the service is failing 50% of the time, the circuit should eventually open.If you reset to zero on every success, it would never open.
        /// </summary>
        [TestMethod]
        public void InterleavedRequests_ShouldEventuallyTripCircuit()
        {
            // Pattern: Fail, Success (Heal), Fail, Fail -> Total 3 failures, 1 heal.
            // Net failures = 2.
            _sut.RegisterFailureAndMaybeOpenCircuit(); // 1
            _sut.RegisterSuccess();                    // 0
            _sut.RegisterFailureAndMaybeOpenCircuit(); // 1
            _sut.RegisterFailureAndMaybeOpenCircuit(); // 2
            Assert.IsFalse(_sut.IsCircuitOpen);

            // One more failure should trip it (Total net = 3)
            _sut.RegisterFailureAndMaybeOpenCircuit();
            Assert.IsTrue(_sut.IsCircuitOpen);
        }

        /// <summary>
        /// The "Stale Cleanup" Test
        /// This is the most critical logic update we made.It ensures that if a circuit "expires" (time passes) but hasn't been reset, the very first success cleans up the dirty timestamp.
        /// </summary>
        [TestMethod]
        public void RegisterSuccess_WhenCircuitIsStale_PerformsFullReset()
        {
            // Arrange: Open the circuit
            _sut.OpenCircuit();

            // Simulate 31 seconds passing so IsCircuitOpen returns false,
            // but the private _circuitOpenedAtTicks is still non-zero.
            var staleTime = DateTime.UtcNow - TimeSpan.FromSeconds(31);
            ForceSetPrivateLong("_circuitOpenedAtTicks", staleTime.Ticks);

            Assert.IsFalse(_sut.IsCircuitOpen, "Circuit should report closed because timer expired.");

            // Act: A success happens
            _sut.RegisterSuccess();

            // Assert: Should have wiped the private ticks to 0
            var ticks = GetPrivateLong("_circuitOpenedAtTicks");
            Assert.AreEqual(0, ticks, "Success should scrub the stale timestamp from the circuit.");
            Assert.AreEqual(0, _sut.FailedRequests, "Success after an outage should reset the failure counter completely.");
        }

        [TestMethod]
        public void FailedRequestsReduce_DoesNotResetCoverage_UntilZero()
        {
            // Arrange
            _sut.RegisterFailureAndMaybeOpenCircuit();
            _sut.RegisterFailureAndMaybeOpenCircuit(); // FailedRequests = 2
            _sut.UpdateCoverage(50);

            // Act
            _sut.FailedRequestsReduce(); // 2 -> 1

            // Assert
            Assert.AreEqual(1, _sut.FailedRequests);
            Assert.AreEqual(50d, _sut.MinCoverage, "Coverage should remain reduced until service is fully healthy.");

            _sut.FailedRequestsReduce(); // 1 -> 0
            Assert.IsNull(_sut.MinCoverage, "Coverage should reset to Null only when FailedRequests hits 0.");
        }

        #endregion

        #region Helpers
        private void ForceSetPrivateLong(string fieldName, long value)
        {
            var field = typeof(SearchStateService).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Could not find private field '{fieldName}' via reflection.");
            field!.SetValue(_sut, value);
        }

        private long GetPrivateLong(string fieldName)
        {
            var field = typeof(SearchStateService).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Could not find private field '{fieldName}' via reflection.");
            return (long)field!.GetValue(_sut)!;
        }

        // Optional: If we ever want to check the private _isThrottled int field
        private int GetPrivateInt(string fieldName)
        {
            var field = typeof(SearchStateService).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            return (int)field!.GetValue(_sut)!;
        }

        #endregion
    }

    internal sealed class TestLogger<T> : ILogger<T>
    {
        public int ErrorCount { get; private set; }
        public int InformationCount { get; private set; }
        public int WarningCount { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning) WarningCount++;
            if (logLevel == LogLevel.Error) ErrorCount++;
            if (logLevel == LogLevel.Information) InformationCount++;
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose() { }
        }
    }
}
