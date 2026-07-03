using Microsoft.Extensions.Logging;

namespace Ph.Azure.Search.Services
{
    /// <summary>
    /// Tracks throttling/health state for Azure Search using lock-free Interlocked patterns.
    /// </summary>
    public sealed class SearchStateService
    {
        public SearchStateService(ILogger<SearchStateService> logger)
        {
            this.logger = logger;
        }

        // Tunables
        private const int MaxFailed = 100;
        private const int CoverageFloor = 25;
        private const int CoverageStep = 10;

        // Sentinel value for "Null" coverage
        private const double CoverageNotSet = -1.0d;
        private readonly ILogger<SearchStateService> logger;

        // Backing fields
        private int _failedRequests;
        private double _minCoverage = CoverageNotSet;
        private int _isThrottled; // 0/1

        // Circuit breaker knobs
        private const int CircuitOpenAfterFailures = 3;                 // open after N consecutive failures
        private static readonly TimeSpan CircuitOpenDuration = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan ProbeEvery = TimeSpan.FromSeconds(10);

        // Ticks store UTC timestamps (DateTime.UtcNow.Ticks)
        private long _circuitOpenedAtTicks;   // 0 => closed
        private long _lastProbeAtTicks;       // 0 => never

        /// <summary>
        /// How many failed Azure Search requests have been observed.
        /// Reads are atomic.
        /// </summary>
        public int FailedRequests => _failedRequests;

        /// <summary>
        /// Current minimum coverage percentage (null means "all").
        /// </summary>
        public double? MinCoverage
        {
            get
            {
                double current = Interlocked.CompareExchange(ref _minCoverage, 0, 0);
                return current <= CoverageNotSet ? null : current;
            }
            set
            {
                double newVal = value.HasValue ? ClampToPercent(value.Value) : CoverageNotSet;
                Interlocked.Exchange(ref _minCoverage, newVal);
            }
        }

        /// <summary>
        /// True if we have observed at least one failure recently.
        /// </summary>
        public bool IsReduced => _failedRequests > 0;

        /// <summary>
        /// Gets whether we are currently throttled: > 1 failure AND coverage < 90%.
        /// </summary>
        public bool IsThrottled
        {
            get => Volatile.Read(ref _isThrottled) == 1;
            set
            {
                int newVal = value ? 1 : 0;
                int oldVal = Interlocked.Exchange(ref _isThrottled, newVal);
                if (oldVal == newVal) return;

                if (value) logger.LogWarning("CIRCUIT OPEN: Azure Search is now throttled.");
                else logger.LogInformation("CIRCUIT CLOSED: Azure Search has recovered.");
            }
        }

        /// <summary>
        /// Decrements the failure counter. 
        /// If it reaches 0, coverage is atomically reset to null.
        /// </summary>
        public int FailedRequestsReduce()
        {
            int current = _failedRequests;

            // Optimization: Don't write if already 0 (avoids cache line invalidation)
            if (current <= 0) return 0;

            // Atomic Decrement
            int result = Interlocked.Decrement(ref _failedRequests);

            // If we dropped below zero (race condition), correct it
            if (result < 0)
            {
                Interlocked.CompareExchange(ref _failedRequests, 0, result);
                result = 0;
            }

            // If we healed completely, reset coverage
            if (result == 0)
            {
                Interlocked.Exchange(ref _minCoverage, CoverageNotSet);
            }

            return result;
        }

        /// <summary>
        /// Increments the failure counter, capping at MaxFailed using a CAS loop.
        /// </summary>
        public int FailedRequestsIncrease()
        {
            int initial, computed;
            SpinWait spin = new();

            while (true)
            {
                initial = _failedRequests;

                // If we are already at max, don't increment, just return max
                if (initial >= MaxFailed) return MaxFailed;

                computed = initial + 1;

                // Atomic Compare-Exchange: 
                // If _failedRequests == initial, set it to computed. 
                // If actualValue == initial (success), break loop.
                if (Interlocked.CompareExchange(ref _failedRequests, computed, initial) == initial)
                {
                    return computed;
                }

                // Another thread changed the value before we could. Spin and try again.
                spin.SpinOnce();
            }
        }

        /// <summary>
        /// Resets failure counter and coverage to healthy state.
        /// </summary>
        public void FailedRequestsReset()
        {
            Interlocked.Exchange(ref _failedRequests, 0);
            Interlocked.Exchange(ref _minCoverage, CoverageNotSet);
        }

        /// <summary>
        /// Updates coverage to a new value (0..100) or null. Values outside range are clamped.
        /// </summary>
        public void UpdateCoverage(double? percent)
        {
            // Calculate the double representation (or sentinel value for null)
            double newVal = percent.HasValue ? ClampToPercent(percent.Value) : CoverageNotSet;

            // Atomically swap the value
            Interlocked.Exchange(ref _minCoverage, newVal);
        }

        /// <summary>
        /// Reduces coverage in response to pressure.
        /// </summary>
        public double? ReduceCoverage()
        {
            double initial, computed;
            SpinWait spin = new();

            while (true)
            {
                // Read current using Interlocked to ensure fresh value
                initial = Interlocked.CompareExchange(ref _minCoverage, 0, 0);

                double currentVal = initial <= CoverageNotSet ? 100d : initial;
                computed = Math.Max(CoverageFloor, currentVal - CoverageStep);

                // Try to swap
                if (Interlocked.CompareExchange(ref _minCoverage, computed, initial) == initial)
                {
                    return computed;
                }

                spin.SpinOnce();
            }
        }

        /// <summary>
        /// Gets the time to delay before making another request, based on failure count.
        /// </summary>
        /// <returns></returns>
        public TimeSpan GetFailedRequestDelay()
        {
            // No lock needed, int read is atomic
            int failed = _failedRequests;

            // If we are healthy (or another thread just reset us), don't wait.
            if (failed <= 0) return TimeSpan.Zero;

            // "Constant Backoff" phase: 
            // If it's just a minor blip (1-3 errors), pause for a static moment rather than calculating a specific curve.
            if (failed <= 3) return TimeSpan.FromMilliseconds(100);

            // "Linear Backoff" phase:
            // 4 errors = 400ms, 10 errors = 1s, etc.
            if (failed < 15) return TimeSpan.FromMilliseconds(failed * 100);

            // Cap at 3 seconds to prevent user requests from hanging indefinitely.
            return TimeSpan.FromSeconds(3);
        }

        // Circuit breaker methods

        public bool IsCircuitOpen
        {
            get
            {
                long openedAt = Interlocked.Read(ref _circuitOpenedAtTicks);
                if (openedAt == 0) return false;

                var opened = new DateTime(openedAt, DateTimeKind.Utc);
                return (DateTime.UtcNow - opened) < CircuitOpenDuration;
            }
        }

        /// <summary>
        /// Open the circuit (if not already open).
        /// </summary>
        public void OpenCircuit()
        {
            // If already open, keep original timestamp (so we don't extend open duration on every failure)
            Interlocked.CompareExchange(ref _circuitOpenedAtTicks, DateTime.UtcNow.Ticks, 0);
            IsThrottled = true;
        }

        /// <summary>
        /// Close the circuit and reset probe timestamps.
        /// </summary>
        public void CloseCircuit()
        {
            Interlocked.Exchange(ref _circuitOpenedAtTicks, 0);
            Interlocked.Exchange(ref _lastProbeAtTicks, 0);
            IsThrottled = false;
        }

        /// <summary>
        /// Returns true if we should allow a probe request while circuit is open.
        /// </summary>
        public bool TryBeginProbe()
        {
            if (!IsCircuitOpen) return true; // circuit is closed (or expired)

            long now = DateTime.UtcNow.Ticks;
            long last = Interlocked.Read(ref _lastProbeAtTicks);

            if (last != 0)
            {
                var lastDt = new DateTime(last, DateTimeKind.Utc);
                if ((DateTime.UtcNow - lastDt) < ProbeEvery)
                    return false;
            }

            Interlocked.Exchange(ref _lastProbeAtTicks, now);
            return true;
        }


        /// <summary>
        /// Call after failures to potentially open circuit.
        /// </summary>
        public void RegisterFailureAndMaybeOpenCircuit()
        {
            int failed = FailedRequestsIncrease();

            // Open circuit once failures exceed threshold OR if coverage already reduced heavily.
            if (failed >= CircuitOpenAfterFailures)
                OpenCircuit();
        }

        /// <summary>
        /// Call after a successful request (or a non-transient error like 404).
        /// </summary>
        public void RegisterSuccess()
        {
            // 1. FAST PATH: 
            // If healthy (0 failures) AND the circuit is clean (0 ticks), do nothing.
            // We read the Ticks directly because we want to know if there is ANY 'dirty' state to clean up.
            if (Volatile.Read(ref _failedRequests) <= 0 && Interlocked.Read(ref _circuitOpenedAtTicks) == 0)
                return;

            // 2. CHECK DIRTY STATE:
            // We don't use 'IsCircuitOpen' here because it returns false if the timer expired.
            // We want to know: "Was the circuit breaker involved?" (i.e., is the timestamp non-zero?)
            long openedAt = Interlocked.Read(ref _circuitOpenedAtTicks);

            // 3. RECOVERY (Probe Succeeded):
            // If the circuit has a timestamp (whether currently Open or just Expired/Half-Open),
            // this success proves the service is back. We must clean up the timestamp.
            if (openedAt != 0)
            {
                FailedRequestsReset(); // Reset count to 0
                CloseCircuit();        // Reset timestamp to 0 (Crucial!)
                return;
            }

            // 4. LEAKY BUCKET (Heal):
            // Circuit is clean (closed), so just reduce the failure count.
            FailedRequestsReduce();
        }

        public override string ToString()
        {
            return $"Failed Requests: {_failedRequests}, Min Coverage: {(MinCoverage.HasValue ? MinCoverage : "Full")}";
        }

        private static double ClampToPercent(double value) => Math.Max(0d, Math.Min(100d, value));
    }
}