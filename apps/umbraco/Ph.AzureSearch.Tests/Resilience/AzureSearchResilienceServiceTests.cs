using System.Diagnostics;
using System.Reflection;
using Azure;
using Microsoft.Extensions.Logging;
using Ph.Azure.Search.Services;
using Ph.AzureSearch.Tests.Models;

namespace Ph.AzureSearch.Tests.Resilience
{
    /// <summary>
    /// Direct tests for <see cref="AzureSearchResilienceService"/>: timeout handling,
    /// transient-status categorisation, circuit short-circuiting, probe-window behaviour
    /// and coverage reduction. Uses a real <see cref="SearchStateService"/> (lock-free,
    /// no external deps) with reflection to manipulate private circuit timestamps when
    /// time travel is required.
    /// </summary>
    [TestClass]
    public class AzureSearchResilienceServiceTests
    {
        private SearchStateService _state = null!;
        private TestLogger<SearchStateService> _stateLogger = null!;
        private TestLogger<AzureSearchResilienceService> _resilienceLogger = null!;
        private AzureSearchResilienceService _sut = null!;

        [TestInitialize]
        public void Setup()
        {
            _stateLogger = new TestLogger<SearchStateService>();
            _resilienceLogger = new TestLogger<AzureSearchResilienceService>();
            _state = new SearchStateService(_stateLogger);
            _sut = new AzureSearchResilienceService(_state, _resilienceLogger);
        }

        #region Happy path & non-failures

        [TestMethod]
        public async Task ExecuteAsync_Success_ReturnsResult_NoStateChange()
        {
            var result = await _sut.ExecuteAsync(_ => Task.FromResult(42), "Test");

            Assert.AreEqual(42, result);
            Assert.AreEqual(0, _state.FailedRequests);
            Assert.IsNull(_state.MinCoverage);
            Assert.IsFalse(_state.IsCircuitOpen);
        }

        [TestMethod]
        public async Task ExecuteAsync_404_DoesNotCountAsFailure()
        {
            await Assert.ThrowsExactlyAsync<RequestFailedException>(async () =>
                await _sut.ExecuteAsync<int>(_ => throw new RequestFailedException(404, "Not found"), "Test"));

            Assert.AreEqual(0, _state.FailedRequests);
            Assert.IsNull(_state.MinCoverage);
            Assert.IsFalse(_state.IsCircuitOpen);
        }

        #endregion

        #region Throttle / transient categorisation

        [TestMethod]
        public async Task ExecuteAsync_429_IncrementsFailures_DoesNotReduceCoverage()
        {
            await Assert.ThrowsExactlyAsync<RequestFailedException>(async () =>
                await _sut.ExecuteAsync<int>(_ => throw new RequestFailedException(429, "Throttled"), "Test"));

            Assert.AreEqual(1, _state.FailedRequests);
            Assert.IsNull(_state.MinCoverage);
        }

        [TestMethod]
        public async Task ExecuteAsync_503_IncrementsFailures_AndReducesCoverage()
        {
            await Assert.ThrowsExactlyAsync<RequestFailedException>(async () =>
                await _sut.ExecuteAsync<int>(_ => throw new RequestFailedException(503, "Unavailable"), "Test"));

            Assert.AreEqual(1, _state.FailedRequests);
            Assert.AreEqual(90d, _state.MinCoverage);
        }

        [TestMethod]
        public async Task ExecuteAsync_504_IncrementsFailures_AndReducesCoverage()
        {
            await Assert.ThrowsExactlyAsync<RequestFailedException>(async () =>
                await _sut.ExecuteAsync<int>(_ => throw new RequestFailedException(504, "Gateway timeout"), "Test"));

            Assert.AreEqual(1, _state.FailedRequests);
            Assert.AreEqual(90d, _state.MinCoverage);
        }

        [TestMethod]
        public async Task ExecuteAsync_RepeatedFailures_OpensCircuit()
        {
            for (int i = 0; i < 3; i++)
            {
                await Assert.ThrowsExactlyAsync<RequestFailedException>(async () =>
                    await _sut.ExecuteAsync<int>(_ => throw new RequestFailedException(503, "Unavailable"), "Test"));
            }

            Assert.IsTrue(_state.IsCircuitOpen);
            Assert.AreEqual(3, _state.FailedRequests);
        }

        [TestMethod]
        [DataRow(400)]
        [DataRow(401)]
        [DataRow(403)]
        public async Task ExecuteAsync_NonTransient4xx_DoesNotCountAsFailure(int status)
        {
            await Assert.ThrowsExactlyAsync<RequestFailedException>(async () =>
                await _sut.ExecuteAsync<int>(_ => throw new RequestFailedException(status, "client error"), "Test"));

            Assert.AreEqual(0, _state.FailedRequests);
        }

        #endregion

        #region Circuit short-circuit & probe window

        [TestMethod]
        public async Task ExecuteAsync_CircuitOpen_OutsideProbeWindow_ThrowsTransientWithoutInvokingAction()
        {
            _state.OpenCircuit();
            // Burn the initial probe slot so we are firmly outside the probe window.
            _state.TryBeginProbe();

            int invocationCount = 0;
            await Assert.ThrowsExactlyAsync<AzureSearchResilienceService.TransientSearchUnavailableException>(async () =>
                await _sut.ExecuteAsync<int>(_ =>
                {
                    Interlocked.Increment(ref invocationCount);
                    return Task.FromResult(1);
                }, "Test"));

            Assert.AreEqual(0, invocationCount, "Action must not run when circuit short-circuits.");
        }

        [TestMethod]
        public async Task ExecuteAsync_CircuitOpen_InsideProbeWindow_InvokesActionOnce_ThenShortCircuits()
        {
            _state.OpenCircuit();
            // No prior probe -> first call should be allowed through as a probe (action throws to keep circuit dirty).

            int invocationCount = 0;

            // Probe attempt — action fails, so circuit stays open and probe timestamp is set.
            await Assert.ThrowsExactlyAsync<RequestFailedException>(async () =>
                await _sut.ExecuteAsync<int>(_ =>
                {
                    Interlocked.Increment(ref invocationCount);
                    throw new RequestFailedException(503, "Still down");
                }, "Test"));

            Assert.AreEqual(1, invocationCount, "First call should probe through the open circuit.");

            // Immediate follow-up — within the 10s probe cooldown, must short-circuit.
            await Assert.ThrowsExactlyAsync<AzureSearchResilienceService.TransientSearchUnavailableException>(async () =>
                await _sut.ExecuteAsync<int>(_ =>
                {
                    Interlocked.Increment(ref invocationCount);
                    return Task.FromResult(1);
                }, "Test"));

            Assert.AreEqual(1, invocationCount, "Second call within probe cooldown must not invoke action.");
        }

        [TestMethod]
        public async Task ExecuteAsync_CircuitOpen_SuccessfulProbe_ClosesCircuit_ResetsState()
        {
            // Drive circuit open with 503s.
            for (int i = 0; i < 3; i++)
            {
                await Assert.ThrowsExactlyAsync<RequestFailedException>(async () =>
                    await _sut.ExecuteAsync<int>(_ => throw new RequestFailedException(503, "Unavailable"), "Test"));
            }
            Assert.IsTrue(_state.IsCircuitOpen);
            Assert.IsNotNull(_state.MinCoverage);

            // Probe success — should fully reset state.
            var result = await _sut.ExecuteAsync(_ => Task.FromResult("ok"), "Test");

            Assert.AreEqual("ok", result);
            Assert.IsFalse(_state.IsCircuitOpen);
            Assert.AreEqual(0, _state.FailedRequests);
            Assert.IsNull(_state.MinCoverage);
        }

        #endregion

        #region Timeout

        [TestMethod]
        public async Task ExecuteAsync_ActionExceedsTimeout_ThrowsAndCountsAsFailure()
        {
            await Assert.ThrowsAsync<OperationCanceledException>(async () =>
                await _sut.ExecuteAsync<int>(async ct =>
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), ct);
                    return 1;
                }, "Test", timeoutOverride: TimeSpan.FromMilliseconds(50)));

            Assert.AreEqual(1, _state.FailedRequests, "Timeout should count as a backend failure.");
        }

        [TestMethod]
        public async Task ExecuteAsync_ExternalCancellationToken_PropagatesWithoutMarkingFailure()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAsync<OperationCanceledException>(async () =>
                await _sut.ExecuteAsync<int>(async ct =>
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), ct);
                    return 1;
                }, "Test", externalCt: cts.Token));

            Assert.AreEqual(0, _state.FailedRequests, "Caller-cancelled requests must not be charged as failures.");
        }

        #endregion

        #region Backoff delay

        [TestMethod]
        public async Task ExecuteAsync_AfterFailures_AppliesDelayBeforeRetry()
        {
            // Seed 4 failures so GetFailedRequestDelay() == 400ms (linear phase).
            // Use 503 so we also exercise the throttling delay path (which uses the same delay).
            for (int i = 0; i < 4; i++)
            {
                _state.RegisterFailureAndMaybeOpenCircuit();
            }
            // Circuit will be open after 3 failures; close it so we exercise the 503 throttle path,
            // not the short-circuit path.
            _state.CloseCircuit();
            // CloseCircuit doesn't change the failed-request count, so delay is still based on 4 failures.
            Assert.AreEqual(TimeSpan.FromMilliseconds(400), _state.GetFailedRequestDelay());

            var sw = Stopwatch.StartNew();
            await Assert.ThrowsExactlyAsync<RequestFailedException>(async () =>
                await _sut.ExecuteAsync<int>(_ => throw new RequestFailedException(503, "Unavailable"), "Test"));
            sw.Stop();

            // Generous lower bound — CI clock skew / scheduling.
            Assert.IsGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(350), sw.Elapsed,
                $"Expected at least ~400ms throttle delay, got {sw.ElapsedMilliseconds}ms.");
        }

        #endregion

        #region Helper / diagnostic surface

        [TestMethod]
        public void IsHandledSearchException_NonCancelException_ReturnsTrue()
        {
            Assert.IsTrue(AzureSearchResilienceService.IsHandledSearchException(
                new RequestFailedException(503, "down"), CancellationToken.None));
            Assert.IsTrue(AzureSearchResilienceService.IsHandledSearchException(
                new InvalidOperationException(), CancellationToken.None));
        }

        [TestMethod]
        public void IsHandledSearchException_OperationCanceledWithCancelledToken_ReturnsFalse()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            Assert.IsFalse(AzureSearchResilienceService.IsHandledSearchException(
                new OperationCanceledException(cts.Token), cts.Token));
        }

        [TestMethod]
        public void MinCoverage_And_IsReduced_ReflectState()
        {
            Assert.IsNull(_sut.MinCoverage);
            Assert.IsFalse(_sut.IsReduced);

            _state.RegisterFailureAndMaybeOpenCircuit();
            _state.ReduceCoverage();

            Assert.AreEqual(90d, _sut.MinCoverage);
            Assert.IsTrue(_sut.IsReduced);
        }

        [TestMethod]
        public async Task ExecuteAsync_CountsAsFailureOverride_OverridesDefaultCategorisation()
        {
            // 404 normally does NOT count as a failure — override forces it to.
            await Assert.ThrowsExactlyAsync<RequestFailedException>(async () =>
                await _sut.ExecuteAsync<int>(
                    _ => throw new RequestFailedException(404, "Not found"),
                    "Test",
                    countsAsFailureOverride: _ => true));

            Assert.AreEqual(1, _state.FailedRequests);
        }

        #endregion

        #region Helpers

        private void ForceSetPrivateLong(string fieldName, long value)
        {
            var field = typeof(SearchStateService).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Could not find private field '{fieldName}' via reflection.");
            field!.SetValue(_state, value);
        }

        #endregion
    }
}
