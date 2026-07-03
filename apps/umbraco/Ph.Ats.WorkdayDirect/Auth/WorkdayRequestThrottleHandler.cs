using Microsoft.Extensions.Logging;

namespace Ph.Ats.WorkdayDirect.Auth
{
    /// <summary>
    /// Applies shared request throttling to outbound Workday HTTP calls.
    /// </summary>
    public sealed class WorkdayRequestThrottleHandler(IWorkdayRequestThrottle workdayRequestThrottle, ILogger<WorkdayRequestThrottleHandler> logger) : DelegatingHandler
    {
        /// <inheritdoc />
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var requestName = $"{request.Method} {request.RequestUri?.AbsolutePath ?? "unknown"}";

            await using var lease = await workdayRequestThrottle.AcquireAsync(requestName, cancellationToken);

            logger.LogDebug("Workday throttle lease acquired for {RequestName}.", requestName);

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
