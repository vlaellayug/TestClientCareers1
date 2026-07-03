using Azure;
using Microsoft.Extensions.Logging;

namespace Ph.Azure.Search.Services
{
    /// <summary>
    /// Encapsulates Azure Search resiliency behaviour such as circuit breaking, timeout handling,
    /// throttling backoff, and search state tracking.
    /// </summary>
    public class AzureSearchResilienceService
    {
        private static readonly TimeSpan DefaultRequestTimeout = TimeSpan.FromSeconds(5);

        private readonly SearchStateService state;
        private readonly ILogger<AzureSearchResilienceService> logger;

        public AzureSearchResilienceService(SearchStateService state, ILogger<AzureSearchResilienceService> logger)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Gets the current minimum coverage to apply to Azure Search requests.
        /// </summary>
        public double? MinCoverage => this.state.MinCoverage;

        /// <summary>
        /// Gets whether the service is currently operating in a reduced state.
        /// </summary>
        public bool IsReduced => this.state.IsReduced;

        /// <summary>
        /// Executes an Azure Search action with timeout, circuit-breaker, and transient-failure handling.
        /// </summary>
        public async Task<TResult> ExecuteAsync<TResult>(Func<CancellationToken, Task<TResult>> action, string operationName, TimeSpan? timeoutOverride = null,
            Func<RequestFailedException, bool>? countsAsFailureOverride = null, CancellationToken externalCt = default)
        {
            if (ShouldShortCircuit(out var isProbe) && !isProbe)
            {
                this.logger.LogDebug("Circuit Open: Blocking {Op}. Failed={Failed}", operationName, this.state.FailedRequests);
                throw new TransientSearchUnavailableException("Circuit is open");
            }

            var timeout = timeoutOverride ?? DefaultRequestTimeout;

            using var timeoutCts = new CancellationTokenSource(timeout);
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(externalCt, timeoutCts.Token);

            try
            {
                var result = await action(linkedCts.Token).ConfigureAwait(false);

                this.state.RegisterSuccess();
                return result;
            }
            catch (OperationCanceledException) when (externalCt.IsCancellationRequested)
            {
                this.logger.LogDebug("{Op} canceled by caller.", operationName);
                throw;
            }
            catch (OperationCanceledException ex) when (timeoutCts.IsCancellationRequested && !externalCt.IsCancellationRequested)
            {
                if (this.state.IsReduced || this.state.IsCircuitOpen)
                {
                    this.logger.LogDebug("{Op} timed out after {Seconds:0.#}s.", operationName, timeout.TotalSeconds);
                }
                else
                {
                    this.logger.LogWarning("{Op} timed out after {Seconds:0.#}s.", operationName, timeout.TotalSeconds);
                }

                this.state.RegisterFailureAndMaybeOpenCircuit();

                throw new OperationCanceledException($"{operationName} timed out after {timeout.TotalSeconds:0.#}s.", ex, linkedCts.Token);
            }
            catch (TransientSearchUnavailableException)
            {
                throw;
            }
            catch (RequestFailedException rfe)
            {
                bool countsAsFailure = countsAsFailureOverride?.Invoke(rfe) ?? DefaultCountsAsFailure(rfe);

                if (countsAsFailure)
                {
                    this.state.RegisterFailureAndMaybeOpenCircuit();
                    await HandleThrottlingExceptionAsync(rfe, externalCt).ConfigureAwait(false);
                }
                else
                {
                    this.state.RegisterSuccess();
                }

                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                this.state.RegisterFailureAndMaybeOpenCircuit();
                HandleGenericFailure(externalCt);
                throw;
            }
        }

        /// <summary>
        /// Handles throttling responses from Azure Search and updates service state accordingly.
        /// </summary>
        public async Task HandleThrottlingAsync(Response raw, CancellationToken ct)
        {
            if (!raw.IsError)
            {
                return;
            }

            if (raw.Status == 429)
            {
                await Task.Delay(this.state.GetFailedRequestDelay(), ct);
            }
            else if (raw.Status == 503 || raw.Status == 504)
            {
                await Task.Delay(this.state.GetFailedRequestDelay(), ct);
                this.state.ReduceCoverage();
            }

            if (raw.Status != 404)
            {
                LogThrottlingEvent(raw.Status, raw.ReasonPhrase);
            }
        }

        /// <summary>
        /// Handles throttling-related request exceptions and updates service state accordingly.
        /// </summary>
        public async Task HandleThrottlingExceptionAsync(RequestFailedException ex, CancellationToken ct)
        {
            if (ex.Status == 429)
            {
                LogThrottlingEvent(ex.Status, ex.Message);
                await Task.Delay(this.state.GetFailedRequestDelay(), ct);
            }
            else if (ex.Status == 503 || ex.Status == 504)
            {
                LogThrottlingEvent(ex.Status, ex.Message);
                await Task.Delay(this.state.GetFailedRequestDelay(), ct);
                this.state.ReduceCoverage();
            }
        }

        /// <summary>
        /// Registers a request failure directly, for example when paging a result set fails after an initial successful query.
        /// </summary>
        public void RegisterFailureAndMaybeOpenCircuit()
        {
            this.state.RegisterFailureAndMaybeOpenCircuit();
        }

        /// <summary>
        /// Determines whether an exception should be handled as a graceful search failure.
        /// </summary>
        public static bool IsHandledSearchException(Exception ex, CancellationToken ct)
        {
            if (ex is OperationCanceledException && ct.IsCancellationRequested)
            {
                return false;
            }

            return true;
        }

        private static bool DefaultCountsAsFailure(RequestFailedException rfe)
        {
            int status = rfe.Status;
            return status == 0 || status == 408 || status == 429 || status >= 500;
        }

        private static void HandleGenericFailure(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
        }

        private void LogThrottlingEvent(int status, string message)
        {
            if (this.state.IsReduced)
            {
                this.logger.LogDebug("Azure Search throttling continuing (Status {Status}): {Message}", status, message);
            }
            else
            {
                this.logger.LogWarning("Azure Search throttling detected (Status {Status}): {Message}", status, message);
            }
        }

        private bool ShouldShortCircuit(out bool isProbe)
        {
            isProbe = false;
            if (!this.state.IsCircuitOpen)
            {
                return false;
            }

            if (this.state.TryBeginProbe())
            {
                isProbe = true;
                return false;
            }

            return true;
        }

        public sealed class TransientSearchUnavailableException : Exception
        {
            public TransientSearchUnavailableException(string message) : base(message)
            {
            }
        }
    }
}
