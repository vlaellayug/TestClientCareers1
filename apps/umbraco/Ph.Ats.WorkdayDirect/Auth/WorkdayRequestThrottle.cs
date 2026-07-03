using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;

namespace Ph.Ats.WorkdayDirect.Auth
{
    /// <summary>
    /// Limits concurrent outbound Workday traffic to reduce request bursts.
    /// </summary>
    public sealed class WorkdayRequestThrottle : IWorkdayRequestThrottle
    {
        private static readonly TimeSpan SaturationWarningThreshold = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan WarningInterval = TimeSpan.FromMinutes(1);

        private readonly SemaphoreSlim semaphore;
        private readonly ILogger<WorkdayRequestThrottle> logger;
        private readonly int maxConcurrentRequests;
        private long lastWarningUtcTicks;

        /// <summary>
        /// Initializes a new instance of the <see cref="WorkdayRequestThrottle"/> class.
        /// </summary>
        public WorkdayRequestThrottle(IOptions<WorkdayConfig> config, ILogger<WorkdayRequestThrottle> logger)
        {
            this.logger = logger;
            maxConcurrentRequests = config.Value.Resilience.MaxConcurrentRequests;
            semaphore = new SemaphoreSlim(maxConcurrentRequests, maxConcurrentRequests);
        }

        /// <inheritdoc />
        public async Task<IAsyncDisposable> AcquireAsync(string requestName, CancellationToken cancellationToken = default)
        {
            var wasSaturated = semaphore.CurrentCount == 0;
            var waitTimer = Stopwatch.StartNew();

            await semaphore.WaitAsync(cancellationToken);

            waitTimer.Stop();

            if (wasSaturated && waitTimer.Elapsed >= SaturationWarningThreshold && ShouldLogSaturationWarning())
            {
                logger.LogWarning("Workday request throttle saturated. Waited {DelayMs} ms to send {RequestName}. Max concurrent requests: {MaxConcurrentRequests}.",
                    waitTimer.ElapsedMilliseconds,
                    requestName,
                    maxConcurrentRequests);
            }

            return new Releaser(semaphore);
        }

        private bool ShouldLogSaturationWarning()
        {
            var nowTicks = DateTime.UtcNow.Ticks;
            var previousTicks = Interlocked.Read(ref lastWarningUtcTicks);

            if (previousTicks != 0 && new DateTime(nowTicks) - new DateTime(previousTicks) < WarningInterval)
            {
                return false;
            }

            Interlocked.Exchange(ref lastWarningUtcTicks, nowTicks);
            return true;
        }

        private sealed class Releaser(SemaphoreSlim semaphore) : IAsyncDisposable
        {
            public ValueTask DisposeAsync()
            {
                semaphore.Release();
                return ValueTask.CompletedTask;
            }
        }
    }
}
