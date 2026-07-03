using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Ph.JobAlerts.Services;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Pins the exponential-backoff-with-jitter formula in <see cref="JobAlertCycleService.ComputeNextAttempt"/>.
    /// The formula is small and right today, but it's the kind of thing that breaks quietly under refactor:
    /// an off-by-one on the exponent doubles every wait, jitter direction flipped means clusters re-align,
    /// and at high attempt counts a missing cap will overflow <see cref="TimeSpan.Ticks"/>.
    /// </summary>
    [TestClass]
    public class BackoffMathTests
    {
        private const double JitterMaxSeconds = 30.0;

        private static JobAlertCycleService BuildCycle(JobAlertConfig config)
        {
            return new JobAlertCycleService(
                Mock.Of<IAlertCreationService>(),
                Mock.Of<IAlertSendingService>(),
                Mock.Of<IMaintenanceService>(),
                Mock.Of<IStorageService>(),
                Mock.Of<IPendingSendRepository>(),
                Mock.Of<ISqlAppLock>(),
                Mock.Of<IBaseUrlResolver>(),
                Options.Create(config),
                Mock.Of<ILogger<JobAlertCycleService>>());
        }

        [TestMethod]
        public void ComputeNextAttempt_Success_ReturnsNow()
        {
            var cycle = BuildCycle(new JobAlertConfig { BaseBackoff = TimeSpan.FromMinutes(2) });

            var before = DateTime.UtcNow;
            var next = cycle.ComputeNextAttempt(attemptCount: 1, SendOutcome.Success);
            var after = DateTime.UtcNow;

            // Successful sends won't be retried, so the value is informational — but it must not be far in the future.
            Assert.IsGreaterThanOrEqualTo(before.AddSeconds(-1), next);
            Assert.IsLessThanOrEqualTo(after.AddSeconds(1), next);
        }

        [TestMethod]
        public void ComputeNextAttempt_Permanent_ReturnsNow()
        {
            var cycle = BuildCycle(new JobAlertConfig { BaseBackoff = TimeSpan.FromMinutes(2) });

            var before = DateTime.UtcNow;
            var next = cycle.ComputeNextAttempt(attemptCount: 3, SendOutcome.Permanent("bad address"));
            var after = DateTime.UtcNow;

            Assert.IsGreaterThanOrEqualTo(before.AddSeconds(-1), next);
            Assert.IsLessThanOrEqualTo(after.AddSeconds(1), next);
        }

        [TestMethod]
        [DataRow(1, 1)]   // attempt 1 → 2^0 = 1x base
        [DataRow(2, 2)]   // attempt 2 → 2^1 = 2x base
        [DataRow(3, 4)]   // attempt 3 → 2^2 = 4x base
        [DataRow(4, 8)]   // attempt 4 → 2^3 = 8x base
        [DataRow(5, 16)]  // attempt 5 → 2^4 = 16x base
        public void ComputeNextAttempt_TransientFailure_ScalesExponentially(int attemptCount, int expectedMultiplier)
        {
            var baseBackoff = TimeSpan.FromMinutes(2);
            var cycle = BuildCycle(new JobAlertConfig { BaseBackoff = baseBackoff });

            var before = DateTime.UtcNow;
            var next = cycle.ComputeNextAttempt(attemptCount, SendOutcome.Transient("smtp 421"));
            var after = DateTime.UtcNow;

            var expectedBase = baseBackoff * expectedMultiplier;
            var minExpected = before + expectedBase;                                            // zero jitter
            var maxExpected = after + expectedBase + TimeSpan.FromSeconds(JitterMaxSeconds);    // max jitter

            Assert.IsGreaterThanOrEqualTo(minExpected, next,
                $"attempt {attemptCount}: next ({next:O}) was earlier than min expected ({minExpected:O}) — exponent likely off");
            Assert.IsLessThanOrEqualTo(maxExpected, next,
                $"attempt {attemptCount}: next ({next:O}) was later than max expected ({maxExpected:O}) — exponent likely off");
        }

        [TestMethod]
        public void ComputeNextAttempt_LargeAttemptCount_DoesNotOverflow()
        {
            // Without the safeExponent = min(attemptCount-1, 12) cap, this would shift past the int64 range
            // and either throw or wrap to a wildly wrong value. The cap means attempt 100 backs off the same
            // amount as attempt 13 — far better than crashing or scheduling NextAttemptAt in the year 9999.
            var cycle = BuildCycle(new JobAlertConfig { BaseBackoff = TimeSpan.FromMinutes(2) });

            var next = cycle.ComputeNextAttempt(attemptCount: 100, SendOutcome.Transient("smtp 421"));

            // Capped at 2^12 = 4096x base. With 2-min base: ~5.7 days plus jitter.
            var maxReasonable = DateTime.UtcNow + TimeSpan.FromMinutes(2) * 4096 + TimeSpan.FromSeconds(JitterMaxSeconds + 5);
            Assert.IsLessThanOrEqualTo(maxReasonable, next, $"backoff overflowed cap: {next:O}");
            Assert.IsGreaterThan(DateTime.UtcNow, next, "backoff should still be in the future");
        }

        [TestMethod]
        public void ComputeNextAttempt_HugeBaseBackoff_DoesNotOverflow()
        {
            var cycle = BuildCycle(new JobAlertConfig { BaseBackoff = TimeSpan.MaxValue / 2 });

            var next = cycle.ComputeNextAttempt(attemptCount: 13, SendOutcome.Transient("smtp 421"));

            Assert.IsGreaterThan(DateTime.UtcNow, next, "backoff should still be in the future");
            Assert.IsLessThan(DateTime.MaxValue, next, "backoff should saturate before DateTime overflows");
        }

        [TestMethod]
        public void ComputeNextAttempt_ZeroBaseBackoff_FallsBackToTwoMinutes()
        {
            // A misconfigured BaseBackoff (zero or negative) shouldn't busy-loop the retry queue.
            var cycle = BuildCycle(new JobAlertConfig { BaseBackoff = TimeSpan.Zero });

            var before = DateTime.UtcNow;
            var next = cycle.ComputeNextAttempt(attemptCount: 1, SendOutcome.Transient("smtp 421"));

            var minExpected = before + TimeSpan.FromMinutes(2);                                            // zero jitter
            var maxExpected = DateTime.UtcNow + TimeSpan.FromMinutes(2) + TimeSpan.FromSeconds(JitterMaxSeconds + 1);

            Assert.IsGreaterThanOrEqualTo(minExpected, next, $"fallback backoff too short: {next:O} vs min {minExpected:O}");
            Assert.IsLessThanOrEqualTo(maxExpected, next, $"fallback backoff too long: {next:O} vs max {maxExpected:O}");
        }

        [TestMethod]
        public void ComputeNextAttempt_JitterIsNonNegative()
        {
            // Jitter should only ever extend the wait, never shorten it. If the formula accidentally became
            // `+ jitter - 15s` (centered) the row would sometimes be due immediately on retry, which defeats
            // the point of backoff. Sample multiple times to make the property test meaningful.
            var baseBackoff = TimeSpan.FromMinutes(2);
            var cycle = BuildCycle(new JobAlertConfig { BaseBackoff = baseBackoff });

            for (var i = 0; i < 50; i++)
            {
                var before = DateTime.UtcNow;
                var next = cycle.ComputeNextAttempt(attemptCount: 1, SendOutcome.Transient("smtp 421"));

                Assert.IsGreaterThanOrEqualTo(before + baseBackoff, next,
                    $"sample {i}: jitter pushed next below baseBackoff floor: {next:O}");
            }
        }
    }
}
