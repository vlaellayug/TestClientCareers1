using System.Net;
using Microsoft.Extensions.Logging;
using Ph.Ats.WorkdayDirect.Config;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

namespace Ph.Import.Ats.WorkdayDirect
{
    /// <summary>
    /// Provides Workday-specific HTTP resilience policies for retry, circuit breaking, and timeout behavior.
    /// </summary>
    public static class WorkdayHttpResiliencePolicies
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

        /// <summary>
        /// Creates a retry policy for Workday HTTP calls.
        /// </summary>
        public static AsyncRetryPolicy<HttpResponseMessage> CreateRetryPolicy(ILogger logger, WorkdayResilience resilience, string clientFamily) =>
            Policy<HttpResponseMessage>
                .Handle<HttpRequestException>()
                .Or<TimeoutRejectedException>()
                .OrResult(IsRetriableResponse)
                .WaitAndRetryAsync(
                    resilience.RetryCount,
                    _ => TimeSpan.Zero,
                    async (outcome, _, retryAttempt, _) =>
                    {
                        var delay = CalculateRetryDelay(outcome, retryAttempt, resilience);

                        logger.LogWarning(
                            "Workday {ClientFamily} retry {RetryAttempt} scheduled in {DelayMs} ms for {Method} {Uri}. Status: {StatusCode}.",
                            clientFamily,
                            retryAttempt,
                            delay.TotalMilliseconds,
                            outcome.Result?.RequestMessage?.Method.Method ?? "unknown",
                            outcome.Result?.RequestMessage?.RequestUri,
                            outcome.Exception is null ? outcome.Result?.StatusCode : null);

                        if (delay > TimeSpan.Zero)
                        {
                            await Task.Delay(delay);
                        }
                    });

        /// <summary>
        /// Creates a circuit breaker policy for Workday HTTP calls.
        /// </summary>
        public static AsyncCircuitBreakerPolicy<HttpResponseMessage> CreateCircuitBreakerPolicy(ILogger logger, string clientFamily) =>
            Policy<HttpResponseMessage>
                .Handle<HttpRequestException>()
                .Or<TimeoutRejectedException>()
                .OrResult(IsRetriableResponse)
                .CircuitBreakerAsync(
                    handledEventsAllowedBeforeBreaking: 5,
                    durationOfBreak: TimeSpan.FromSeconds(30),
                    onBreak: (outcome, breakDelay) =>
                    {
                        var reason = outcome.Exception != null
                            ? outcome.Exception.Message
                            : $"{(int?)outcome.Result?.StatusCode} {outcome.Result?.StatusCode}";

                        logger.LogWarning(
                            "Workday {ClientFamily} circuit broken for {DelayMs} ms due to {Reason}.",
                            clientFamily,
                            breakDelay.TotalMilliseconds,
                            reason);
                    },
                    onReset: () => logger.LogInformation("Workday {ClientFamily} circuit reset.", clientFamily),
                    onHalfOpen: () => logger.LogInformation("Workday {ClientFamily} circuit half-open.", clientFamily));

        /// <summary>
        /// Creates the timeout policy for Workday HTTP calls.
        /// </summary>
        public static AsyncTimeoutPolicy<HttpResponseMessage> CreateTimeoutPolicy() => Policy.TimeoutAsync<HttpResponseMessage>(Timeout);

        /// <summary>
        /// Calculates the retry delay for the supplied HTTP outcome.
        /// </summary>
        public static TimeSpan CalculateRetryDelay(DelegateResult<HttpResponseMessage> outcome, int retryAttempt, WorkdayResilience resilience)
        {
            var retryAfterDelay = TryGetRetryAfterDelay(outcome.Result);
            if (retryAfterDelay.HasValue)
            {
                return retryAfterDelay.Value;
            }

            var exponentialDelayMs = resilience.BaseRetryDelayMs * Math.Pow(2, retryAttempt - 1);
            var jitterMs = Random.Shared.Next(0, resilience.BaseRetryDelayMs);
            var boundedDelayMs = Math.Min(exponentialDelayMs + jitterMs, resilience.MaxRetryDelayMs);

            return TimeSpan.FromMilliseconds(boundedDelayMs);
        }

        private static bool IsRetriableResponse(HttpResponseMessage response) =>
            (int)response.StatusCode >= 500
            || response.StatusCode == HttpStatusCode.RequestTimeout
            || response.StatusCode == HttpStatusCode.TooManyRequests;

        private static TimeSpan? TryGetRetryAfterDelay(HttpResponseMessage? response)
        {
            if (response?.Headers.RetryAfter == null)
            {
                return null;
            }

            if (response.Headers.RetryAfter.Delta.HasValue)
            {
                return response.Headers.RetryAfter.Delta.Value > TimeSpan.Zero ? response.Headers.RetryAfter.Delta.Value : TimeSpan.Zero;
            }

            if (response.Headers.RetryAfter.Date.HasValue)
            {
                var delay = response.Headers.RetryAfter.Date.Value - DateTimeOffset.UtcNow;
                return delay > TimeSpan.Zero ? delay : TimeSpan.Zero;
            }

            return null;
        }
    }
}
