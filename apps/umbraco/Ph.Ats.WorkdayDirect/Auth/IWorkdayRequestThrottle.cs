namespace Ph.Ats.WorkdayDirect.Auth
{
    /// <summary>
    /// Coordinates concurrent outbound Workday HTTP requests.
    /// </summary>
    public interface IWorkdayRequestThrottle
    {
        /// <summary>
        /// Waits for capacity to send a Workday request and returns a lease that must be disposed when the request completes.
        /// </summary>
        /// <param name="requestName">A short request label for diagnostics.</param>
        /// <param name="cancellationToken">A cancellation token.</param>
        /// <returns>A disposable lease that releases the slot.</returns>
        Task<IAsyncDisposable> AcquireAsync(string requestName, CancellationToken cancellationToken = default);
    }
}
